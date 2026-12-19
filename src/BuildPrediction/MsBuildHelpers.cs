// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.Build.Exceptions;
using Microsoft.Build.Execution;
using Microsoft.Build.FileSystem;
using Microsoft.Build.Prediction.Predictors;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// Helper methods for working with the MSBuild object model.
    /// </summary>
    internal static class MsBuildHelpers
    {
        /// <summary>
        /// MSBuild include list-string delimiters.
        /// </summary>
        /// <remarks>
        /// These are common split characters for dealing with MSBuild string-lists of the form
        /// 'item1;item2;item3', '   item1    ; \n\titem2 ; \r\n       item3', and so forth.
        /// </remarks>
        private static readonly char[] IncludeDelimiters = { ';', '\n', '\r', '\t' };

        private static readonly string RelativeSpecifier = "." + Path.DirectorySeparatorChar;

        /// <summary>
        /// Characters which may cause <see cref="ProjectInstance.ExpandString(string)"/> to change a value: properties, items and escapes.
        /// </summary>
        private static readonly char[] ExpandableCharacters = { '$', '@', '%' };

        private static readonly ConcurrentDictionary<string, string[]> LiteralTargetListCache = new ConcurrentDictionary<string, string[]>(StringComparer.Ordinal);

        /// <summary>
        /// Splits a given file list based on delimiters into a size-optimized list.
        /// If you only need an Enumerable, use <see cref="SplitStringListEnumerable" />.
        /// </summary>
        /// <param name="stringList">
        /// An MSBuild string-list, where whitespace is ignored and the semicolon ';' is used as a separator.
        /// </param>
        /// <returns>A size-optimized list of strings resulting from parsing the string-list.</returns>
        public static List<string> SplitStringList(this string stringList)
        {
            string[] split = stringList.Trim().Split(IncludeDelimiters, StringSplitOptions.RemoveEmptyEntries);
            var splitList = new List<string>(split.Length);
            foreach (string s in split)
            {
                string trimmed = s.Trim();
                if (trimmed.Length > 0)
                {
                    splitList.Add(trimmed);
                }
            }

            return splitList;
        }

        /// <summary>
        /// Splits a given file list based on delimiters into an enumerable.
        /// If you need a size-optimized list, use <see cref="SplitStringList"/>.
        /// </summary>
        /// <param name="stringList">
        /// An MSBuild string-list, where whitespace is ignored and the semicolon ';' is used as a separator.
        /// </param>
        /// <returns>A size-optimized list of strings resulting from parsing the string-list.</returns>
        public static IEnumerable<string> SplitStringListEnumerable(this string stringList)
        {
            return stringList.Trim().Split(IncludeDelimiters, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0);
        }

        /// <summary>
        /// Given a target name, gets set of targets that are to be executed,
        /// for the provided target name and all targets that those depend on.
        /// </summary>
        /// <param name="projectInstance">An MSBuild Project instance to use for context.</param>
        /// <param name="evaluatedTargetName">Evaluated target name that we should analyze.</param>
        /// <param name="activeTargets">Collection into which targets should be added.</param>
        /// <param name="fileSystem">The file system that target conditions' Exists() checks are reported to.</param>
        /// <param name="inactiveTargets">
        /// Optional set of targets known to never become active because they do not exist or their condition is false.
        /// It is used to avoid re-evaluating those targets and is updated with newly found ones.
        /// </param>
        public static bool AddToActiveTargets(
            this ProjectInstance projectInstance,
            string evaluatedTargetName,
            Dictionary<string, ProjectTargetInstance> activeTargets,
            MSBuildFileSystemBase fileSystem,
            HashSet<string> inactiveTargets = null)
        {
            // Avoid circular dependencies
            if (activeTargets.ContainsKey(evaluatedTargetName)
                || (inactiveTargets != null && inactiveTargets.Contains(evaluatedTargetName)))
            {
                return false;
            }

            // The Project or its includes might not actually include the target name.
            if (projectInstance.Targets.TryGetValue(evaluatedTargetName, out ProjectTargetInstance target)
                && projectInstance.EvaluateConditionCarefully(target.Condition, fileSystem))
            {
                activeTargets.Add(evaluatedTargetName, target);

                // Parse all parent targets that current target depends on.
                string[] dependsOnTargets = EvaluateTargetList(projectInstance, target.DependsOnTargets);
                foreach (string dependsOnTarget in dependsOnTargets)
                {
                    AddToActiveTargets(projectInstance, dependsOnTarget, activeTargets, fileSystem, inactiveTargets);
                }

                return true;
            }

            inactiveTargets?.Add(evaluatedTargetName);
            return false;
        }

        /// <summary>
        /// Expand (recursively) set of active targets to include targets which reference any
        /// of the active targets with BeforeTarget or AfterTarget.
        /// </summary>
        /// <param name="projectInstance">An MSBuild Project instance to use for context.</param>
        /// <param name="activeTargets">
        /// Set of active targets. Will be modified in place to add targets that reference this
        /// graph with BeforeTarget or AfterTarget.
        /// </param>
        /// <param name="fileSystem">The file system that target conditions' Exists() checks are reported to.</param>
        public static void AddBeforeAndAfterTargets(this ProjectInstance projectInstance, Dictionary<string, ProjectTargetInstance> activeTargets, MSBuildFileSystemBase fileSystem)
        {
            // Projects typically have 1000+ targets, so expand the BeforeTargets/AfterTargets of each target only once
            // rather than on every pass below. Targets which hook nothing can never be added by a pass, so skip them.
            var hookingTargets = new List<KeyValuePair<string, string[]>>();
            foreach (KeyValuePair<string, ProjectTargetInstance> pair in projectInstance.Targets)
            {
                if (activeTargets.ContainsKey(pair.Key))
                {
                    continue;
                }

                string[] hookedTargets = GetHookedTargets(projectInstance, pair.Value);
                if (hookedTargets.Length > 0)
                {
                    hookingTargets.Add(new KeyValuePair<string, string[]>(pair.Key, hookedTargets));
                }
            }

            var inactiveTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var newTargetsToConsider = true;
            while (newTargetsToConsider)
            {
                newTargetsToConsider = false;

                foreach (KeyValuePair<string, string[]> hookingTarget in hookingTargets)
                {
                    string targetName = hookingTarget.Key;

                    // If the target is not already in our list of active targets ...
                    if (activeTargets.ContainsKey(targetName) || inactiveTargets.Contains(targetName))
                    {
                        continue;
                    }

                    foreach (string hookedTarget in hookingTarget.Value)
                    {
                        // ... and it hooks a running target with BeforeTargets/AfterTargets ...
                        if (activeTargets.ContainsKey(hookedTarget))
                        {
                            // ... then add it to the list of running targets ...
                            newTargetsToConsider |= projectInstance.AddToActiveTargets(targetName, activeTargets, fileSystem, inactiveTargets);
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Evaluates a condition in the context of a flattened ProjectInstance,
        /// avoiding processing where the condition contains constructs that are
        /// difficult to evaluate statically.
        /// </summary>
        /// <param name="projectInstance">An MSBuild Project instance to use for context.</param>
        /// <param name="condition">The condition.</param>
        /// <param name="fileSystem">The file system that the condition's Exists() checks are reported to.</param>
        /// <returns>
        /// If condition true or false. If any MSBuild project exception is thrown during evaluation,
        /// result will be false.
        /// </returns>
        /// <exception cref="InvalidProjectFileException">
        /// Thrown by MSBuild when evaluation fails. This exception cannot be easily
        /// handled locally, e.g. by catching and returning false, as it will usually
        /// leave the Project in a bad state, e.g. an empty Targets collection,
        /// which will affect downstream code that tries to evaluate targets.
        /// </exception>
        public static bool EvaluateConditionCarefully(this ProjectInstance projectInstance, string condition, MSBuildFileSystemBase fileSystem)
        {
            // To avoid extra work, return true (default) if condition is empty.
            if (string.IsNullOrWhiteSpace(condition))
            {
                return true;
            }

            // We cannot handle %(...) metadata accesses in conditions. For example, see these conditions
            // in Microsoft.WebApplication.targets:
            //
            //   <Copy SourceFiles="@(Content)" Condition="'%(Content.Link)' == ''"
            //   <Copy SourceFiles="@(Content)" Condition="!$(DisableLinkInCopyWebApplication) And '%(Content.Link)' != ''"
            //
            // Attempting to evaluate these conditions throws an MSB4191 exception from
            // Project.ReevaluateIfNecessary(), trashing Project (Project.Targets collection
            // becomes empty, for example). Extra info at:
            // http://stackoverflow.com/questions/4721879/ms-build-access-compiler-settings-in-a-subsequent-task
            // ProjectInstance.EvaluateCondition() also does not support bare metadata based condition parsing,
            // it uses the internal Expander class with option ExpandPropertiesAndItems but not the
            // more extensive ExpandAll or ExpandMetadata.
            // https://github.com/Microsoft/msbuild/blob/master/src/Build/Instance/ProjectInstance.cs#L1763
            if (condition.IndexOf("%(", StringComparison.Ordinal) != -1)
            {
                return false;
            }

            // ProjectInstance.EvaluateCondition() checks Exists() with MSBuild's own file system rather than the host's.
            ReportExistsChecks(projectInstance, condition, fileSystem);

            try
            {
#pragma warning disable RS0030 // Banned APIs. Its Exists() checks were reported above.
                return projectInstance.EvaluateCondition(condition);
#pragma warning restore RS0030
            }
            catch (InvalidProjectFileException)
            {
                // In some cases, the condition may not evaluate properly until targets have actually been executed.
                // For example, the condition `Condition="$(Foo)"` where the property Foo is not defined except inside a target which runs before the target with the condition.
                // To be conservative, assume these conditions evaluate to true.
                return true;
            }
        }

        /// <summary>
        /// Determines whether the CopyToOutputDirectory metadata is a value which would typically cause it to be copied.
        /// </summary>
        /// <remarks>
        /// See the GetCopyToOutputDirectoryItems target: https://github.com/microsoft/msbuild/blob/master/src/Tasks/Microsoft.Common.CurrentVersion.targets.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool ShouldCopyToOutputDirectory(this ProjectItemInstance item) => item.ShouldCopyToDirectory(GetCopyToOutputDirectoryItemsGraphPredictor.CopyToOutputDirectoryMetadataName);

        /// <summary>
        /// Determines whether the CopyToPublishDirectory metadata is a value which would typically cause it to be copied.
        /// </summary>
        /// <remarks>
        /// See the CopyToPublishDirectory target: https://github.com/dotnet/sdk/blob/master/src/Tasks/Microsoft.NET.Build.Tasks/targets/Microsoft.NET.Publish.targets.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool ShouldCopyToPublishDirectory(this ProjectItemInstance item) => item.ShouldCopyToDirectory(GetCopyToPublishDirectoryItemsGraphPredictor.CopyToPublishDirectoryMetadataName);

        /// <summary>
        /// Determines whether the metadata value is a value which would typically cause it to be copied.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool ShouldCopyToDirectory(this ProjectItemInstance item, string metadataName)
        {
            var copyToDirectoryValue = item.GetMetadataValue(metadataName);
            return copyToDirectoryValue.Equals("Always", StringComparison.OrdinalIgnoreCase)
                || copyToDirectoryValue.Equals("PreserveNewest", StringComparison.OrdinalIgnoreCase)
                || copyToDirectoryValue.Equals("IfDifferent", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Determines what the TargetPath metadata would be set to after calling the AssignTargetPath task.
        /// </summary>
        /// <remarks>
        /// See: https://github.com/microsoft/msbuild/blob/master/src/Tasks/AssignTargetPath.cs.
        /// </remarks>
        public static string GetTargetPath(this ProjectItemInstance item)
        {
            // If TargetPath is already set, it takes priority.
            string targetPath = item.GetMetadataValue("TargetPath");
            if (!string.IsNullOrEmpty(targetPath))
            {
                return targetPath;
            }

            // If file has a link, use that.
            string link = item.GetMetadataValue("Link");
            if (!string.IsNullOrEmpty(link))
            {
                return link;
            }

            var evaluatedInclude = item.EvaluatedInclude;

            // If the file path is relative and doesn't contain any relative specifiers then just use the file path as-is
            if (!Path.IsPathRooted(evaluatedInclude) && !evaluatedInclude.Contains(RelativeSpecifier, StringComparison.Ordinal))
            {
                return evaluatedInclude;
            }

            // Normalize the path
            string evaluatedIncludeFullPath = Path.GetFullPath(evaluatedInclude);

            string projectDir = item.Project.Directory;
            bool projectDirHasTrailingSlash = projectDir[projectDir.Length - 1] == Path.DirectorySeparatorChar;

            // If the item is under the project dir, return the relative path from the project dir.
            if (evaluatedIncludeFullPath.StartsWith(projectDir, StringComparison.OrdinalIgnoreCase)
                && (projectDirHasTrailingSlash
                    || (evaluatedIncludeFullPath.Length > projectDir.Length && evaluatedIncludeFullPath[projectDir.Length] == Path.DirectorySeparatorChar)))
            {
                return evaluatedIncludeFullPath.Substring(projectDir.Length + (projectDirHasTrailingSlash ? 0 : 1));
            }

            // The item is not under the project dir. Return the filename only.
            return Path.GetFileName(evaluatedInclude);
        }

        /// <summary>
        /// Determines whether a C++ build consumes items of the given type: Link, Lib, or ImpLib.
        /// </summary>
        /// <remarks>
        /// Microsoft.CppBuild.targets runs the _Link, _Lib, and _ImpLib targets only when LinkCompiled, LibCompiled, and
        /// ImpLibCompiled are true, respectively. Microsoft.Cpp.Common.props sets those properties based on ConfigurationType.
        /// </remarks>
        public static bool IsCppItemTypeConsumed(this ProjectInstance projectInstance, string itemType)
        {
            string propertyName = itemType switch
            {
                LinkItemsPredictor.LinkItemName => LinkItemsPredictor.LinkCompiledPropertyName,
                LinkItemsPredictor.LibItemName => LinkItemsPredictor.LibCompiledPropertyName,
                LinkItemsPredictor.ImpLibItemName => LinkItemsPredictor.ImpLibCompiledPropertyName,
                _ => throw new ArgumentException($"Unexpected C++ item type: {itemType}", nameof(itemType)),
            };

            return projectInstance.GetPropertyValue(propertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Checks the paths a condition's Exists() functions test through <paramref name="fileSystem"/>, so a host file system
        /// observes them. This doesn't change the result. Every Exists() is checked, even one that a short-circuited
        /// And/Or wouldn't evaluate.
        /// </summary>
        internal static void ReportExistsChecks(ProjectInstance projectInstance, string condition, MSBuildFileSystemBase fileSystem)
        {
            // Without a host file system there's nobody to report to.
            if (fileSystem is DefaultFileSystem || condition.IndexOf("exists", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return;
            }

            foreach (string argument in GetExistsArguments(condition))
            {
                try
                {
                    // Like Exists(): an empty path doesn't exist, and a relative one is relative to the project.
                    string path = projectInstance.ExpandString(argument).Trim();
                    if (path.Length > 0 && path.IndexOf(';') < 0)
                    {
                        fileSystem.FileOrDirectoryExists(Path.Combine(projectInstance.Directory, path));
                    }
                }
                catch (Exception ex) when (ex is InvalidProjectFileException || ex is ArgumentException || ex is NotSupportedException || ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Exists() is false for a path it can't check; the condition itself reports expansion errors.
                }
            }
        }

        /// <summary>
        /// Gets the unexpanded arguments of the Exists() functions in a condition, without quotes. Item functions
        /// (@(Items->Exists())) and property functions ($([System.IO.File]::Exists(...))) aren't Exists() functions.
        /// </summary>
        internal static IEnumerable<string> GetExistsArguments(string condition)
        {
            const string FunctionName = "exists";
            int index = 0;
            while ((index = condition.IndexOf(FunctionName, index, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                int start = index;
                index += FunctionName.Length;
                char previous = start > 0 ? condition[start - 1] : ' ';
                if (char.IsLetterOrDigit(previous) || previous == '_' || previous == '>' || previous == ':' || previous == '.')
                {
                    continue;
                }

                int position = SkipWhitespace(condition, index);
                if (position >= condition.Length || condition[position] != '(')
                {
                    continue;
                }

                position = SkipWhitespace(condition, position + 1);
                if (position >= condition.Length)
                {
                    yield break;
                }

                string argument;
                if (condition[position] == '\'')
                {
                    int end = FindEndOfArgument(condition, position + 1, '\'');
                    argument = condition.Substring(position + 1, end - position - 1);
                    index = end;
                }
                else
                {
                    int end = FindEndOfArgument(condition, position, ')');
                    argument = condition.Substring(position, end - position).Trim();
                    index = end;
                }

                yield return argument;
            }
        }

        private static string[] GetHookedTargets(ProjectInstance projectInstance, ProjectTargetInstance target)
        {
            string[] afterTargets = EvaluateTargetList(projectInstance, target.AfterTargets);
            string[] beforeTargets = EvaluateTargetList(projectInstance, target.BeforeTargets);
            if (beforeTargets.Length == 0)
            {
                return afterTargets;
            }

            if (afterTargets.Length == 0)
            {
                return beforeTargets;
            }

            var hookedTargets = new string[afterTargets.Length + beforeTargets.Length];
            afterTargets.CopyTo(hookedTargets, 0);
            beforeTargets.CopyTo(hookedTargets, afterTargets.Length);
            return hookedTargets;
        }

        private static string[] EvaluateTargetList(ProjectInstance projectInstance, string unevaluatedValue)
        {
            if (string.IsNullOrWhiteSpace(unevaluatedValue))
            {
                return Array.Empty<string>();
            }

            // Values without properties, items or escaped characters expand to themselves. These come from shared
            // targets files, so the split result can be shared across projects too.
            if (unevaluatedValue.IndexOfAny(ExpandableCharacters) == -1)
            {
                return LiteralTargetListCache.GetOrAdd(unevaluatedValue, value => SplitStringListEnumerable(value).ToArray());
            }

            return SplitStringListEnumerable(projectInstance.ExpandString(unevaluatedValue)).ToArray();
        }

        private static int SkipWhitespace(string text, int index)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
            {
                index++;
            }

            return index;
        }

        // Finds the terminator of an argument outside any $(...), @(...) or %(...) it contains, or the end of the text.
        private static int FindEndOfArgument(string text, int index, char terminator)
        {
            int depth = 0;
            for (; index < text.Length; index++)
            {
                char c = text[index];
                if (c == '(' && (depth > 0 || (index > 0 && (text[index - 1] == '$' || text[index - 1] == '@' || text[index - 1] == '%'))))
                {
                    depth++;
                }
                else if (c == ')' && depth > 0)
                {
                    depth--;
                }
                else if (c == terminator && depth == 0)
                {
                    break;
                }
            }

            return index;
        }
    }
}