// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// A file glob relative to a base directory, matched like MSBuild's: <c>**</c> matches any number of directories,
    /// <c>*</c> any characters within a path segment, and <c>?</c> one character. Paths compare case-insensitively on
    /// Windows.
    /// </summary>
    internal sealed class Glob
    {
        private static readonly char[] Separators = { '/', '\\' };
        private static readonly char[] Wildcards = { '*', '?' };

        private readonly Regex _regex;

        private Glob(string fixedDirectoryPart, Regex regex)
        {
            FixedDirectoryPart = fixedDirectoryPart;
            _regex = regex;
        }

        /// <summary>Gets the full path of the directory the glob matches under, with a trailing separator.</summary>
        public string FixedDirectoryPart { get; }

        /// <summary>Parses a glob.</summary>
        /// <param name="baseDirectory">The directory a relative glob is relative to.</param>
        /// <param name="pattern">The glob.</param>
        /// <returns>The parsed glob.</returns>
        public static Glob Parse(string baseDirectory, string pattern)
        {
            string[] segments = pattern.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            int firstWildcard = Array.FindIndex(segments, segment => segment.IndexOfAny(Wildcards) >= 0);
            int fixedCount = firstWildcard < 0 ? Math.Max(0, segments.Length - 1) : firstWildcard;

            string fixedPart = string.Join(Path.DirectorySeparatorChar.ToString(), segments, 0, fixedCount);
            string root = Path.IsPathRooted(pattern) ? Path.GetPathRoot(pattern) : baseDirectory;
            string fixedDirectory = Path.GetFullPath(Path.Combine(root, fixedPart));
            if (fixedDirectory[fixedDirectory.Length - 1] != Path.DirectorySeparatorChar)
            {
                fixedDirectory += Path.DirectorySeparatorChar;
            }

            var regex = new StringBuilder("^").Append(Regex.Escape(fixedDirectory));
            for (int i = fixedCount; i < segments.Length; i++)
            {
                bool last = i == segments.Length - 1;
                if (segments[i] == "**")
                {
                    // Any number of directories; at the end, anything under them.
                    regex.Append(last ? ".*" : @"(?:[^\\/]+[\\/])*");
                    continue;
                }

                foreach (char c in segments[i])
                {
                    regex.Append(c switch
                    {
                        '*' => @"[^\\/]*",
                        '?' => @"[^\\/]",
                        _ => Regex.Escape(c.ToString()),
                    });
                }

                if (!last)
                {
                    regex.Append(@"[\\/]");
                }
            }

            regex.Append('$');
            RegexOptions options = RegexOptions.CultureInvariant | (PathComparer.Comparison == StringComparison.OrdinalIgnoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
            return new Glob(fixedDirectory, new Regex(regex.ToString(), options));
        }

        /// <summary>Gets whether a full path matches any of the include globs and none of the exclude globs.</summary>
        /// <param name="path">The full path.</param>
        /// <param name="includes">The include globs.</param>
        /// <param name="excludes">The exclude globs.</param>
        /// <returns>Whether the path matches.</returns>
        public static bool IsMatch(string path, IReadOnlyList<Glob> includes, IReadOnlyList<Glob> excludes)
        {
            bool included = false;
            foreach (Glob include in includes)
            {
                if (include.IsMatch(path))
                {
                    included = true;
                    break;
                }
            }

            if (!included)
            {
                return false;
            }

            foreach (Glob exclude in excludes)
            {
                if (exclude.IsMatch(path))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Gets whether a full path matches the glob.</summary>
        /// <param name="path">The full path.</param>
        /// <returns>Whether it matches.</returns>
        public bool IsMatch(string path) => _regex.IsMatch(path);
    }
}