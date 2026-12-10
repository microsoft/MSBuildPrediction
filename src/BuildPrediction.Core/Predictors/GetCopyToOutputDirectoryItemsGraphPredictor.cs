// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts files copied from dependencies in the GetCopyToOutputDirectoryItems.
    /// </summary>
    public sealed class GetCopyToOutputDirectoryItemsGraphPredictor : IProjectGraphPredictor
    {
        internal const string UseCommonOutputDirectoryPropertyName = "UseCommonOutputDirectory";
        internal const string OutDirPropertyName = "OutDir";
        internal const string MSBuildCopyContentTransitivelyPropertyName = "MSBuildCopyContentTransitively";
        internal const string CopyToOutputDirectoryMetadataName = "CopyToOutputDirectory";
        internal const string HasRuntimeOutputPropertyName = "HasRuntimeOutput";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(IPredictionGraphNode projectGraphNode, ProjectPredictionContext predictionContext)
        {
            string outDir = projectGraphNode.Project.GetPropertyValue(OutDirPropertyName);
            HashSet<IPredictionGraphNode> visitedNodes = new();
            PredictInputsAndOutputs(projectGraphNode, outDir, predictionContext, visitedNodes);
        }

        private static void PredictInputsAndOutputs(
            IPredictionGraphNode projectGraphNode,
            string outDir,
            ProjectPredictionContext predictionContext,
            HashSet<IPredictionGraphNode> visitedNodes)
        {
            IPredictionProject project = projectGraphNode.Project;

            // The GetCopyToOutputDirectoryItems target gets called on all dependencies, unless UseCommonOutputDirectory is set to true.
            var useCommonOutputDirectory = project.GetPropertyValue(UseCommonOutputDirectoryPropertyName);
            if (!useCommonOutputDirectory.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                bool copyContentTransitively = project.GetPropertyValue(MSBuildCopyContentTransitivelyPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
                Dictionary<string, ProjectReferenceContentInfo> projectReferenceContentByPath = GetProjectReferenceContentByPath(project);

                foreach (IPredictionGraphNode dependency in projectGraphNode.ProjectReferences)
                {
                    ReportProjectReferenceOutput(
                        dependency.Project,
                        outDir,
                        predictionContext,
                        projectReferenceContentByPath);

                    if (!visitedNodes.Add(dependency))
                    {
                        // Avoid duplicate predictions
                        continue;
                    }

                    // If transitive, recurse
                    if (copyContentTransitively)
                    {
                        PredictInputsAndOutputs(dependency, outDir, predictionContext, visitedNodes);
                    }

                    // Process each item type considered in GetCopyToOutputDirectoryItems. Yes, Compile is considered.
                    ReportCopyToOutputDirectoryItemsAsInputs(dependency.Project, ContentItemsPredictor.ContentItemName, outDir, predictionContext);
                    ReportCopyToOutputDirectoryItemsAsInputs(dependency.Project, ContentItemsPredictor.ContentWithTargetPathItemName, outDir, predictionContext);
                    ReportCopyToOutputDirectoryItemsAsInputs(dependency.Project, EmbeddedResourceItemsPredictor.EmbeddedResourceItemName, outDir, predictionContext);
                    ReportCopyToOutputDirectoryItemsAsInputs(dependency.Project, CompileItemsPredictor.CompileItemName, outDir, predictionContext);
                    ReportCopyToOutputDirectoryItemsAsInputs(dependency.Project, NoneItemsPredictor.NoneItemName, outDir, predictionContext);

                    // Process each item type considered in GetCopyToOutputDirectoryXamlAppDefs
                    ReportCopyToOutputDirectoryItemsAsInputs(dependency.Project, XamlAppDefPredictor.XamlAppDefItemName, outDir, predictionContext);

                    // Process items added by AddDepsJsonAndRuntimeConfigToCopyItemsForReferencingProjects
                    bool hasRuntimeOutput = dependency.Project.GetPropertyValue(HasRuntimeOutputPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
                    if (hasRuntimeOutput)
                    {
                        if (dependency.Project.GetPropertyValue(GenerateBuildDependencyFilePredictor.GenerateDependencyFilePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
                        {
                            string projectDepsFilePath = dependency.Project.GetPropertyValue(GenerateBuildDependencyFilePredictor.ProjectDepsFilePathPropertyName);
                            if (!string.IsNullOrEmpty(projectDepsFilePath))
                            {
                                predictionContext.ReportInputFile(projectDepsFilePath);
                                predictionContext.ReportOutputFile(Path.Combine(outDir, Path.GetFileName(projectDepsFilePath)));
                            }
                        }

                        if (dependency.Project.GetPropertyValue(GenerateRuntimeConfigurationFilesPredictor.GenerateRuntimeConfigurationFilesPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
                        {
                            string projectRuntimeConfigFilePath = dependency.Project.GetPropertyValue(GenerateRuntimeConfigurationFilesPredictor.ProjectRuntimeConfigFilePathPropertyName);
                            if (!string.IsNullOrEmpty(projectRuntimeConfigFilePath))
                            {
                                predictionContext.ReportInputFile(projectRuntimeConfigFilePath);
                                predictionContext.ReportOutputFile(Path.Combine(outDir, Path.GetFileName(projectRuntimeConfigFilePath)));
                            }

                            string projectRuntimeConfigDevFilePath = dependency.Project.GetPropertyValue(GenerateRuntimeConfigurationFilesPredictor.ProjectRuntimeConfigDevFilePathPropertyName);
                            if (!string.IsNullOrEmpty(projectRuntimeConfigDevFilePath))
                            {
                                predictionContext.ReportInputFile(projectRuntimeConfigDevFilePath);
                                predictionContext.ReportOutputFile(Path.Combine(outDir, Path.GetFileName(projectRuntimeConfigDevFilePath)));
                            }
                        }
                    }

                    // FakesV2 projects add Fakes assemblies as content which are transitively copied to referencing projects. See CopyFakesAssembliesToOutputDir target.
                    if (dependency.Project.GetPropertyValue(FakesPredictor.FakesImportedPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase)
                        && dependency.Project.GetPropertyValue(FakesPredictor.FakesUseV2GenerationPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
                    {
                        string fakesOutputPath = dependency.Project.GetPropertyValue(FakesPredictor.FakesOutputPathPropertyName);
                        if (!string.IsNullOrWhiteSpace(fakesOutputPath))
                        {
                            // Make it absolute since it may be relative to the dependency project
                            fakesOutputPath = Path.Combine(dependency.Project.Directory, fakesOutputPath);

                            foreach (IPredictionItem item in dependency.Project.GetItems(FakesPredictor.FakesItemName))
                            {
                                string fakesAssemblyFileName = $"{Path.GetFileNameWithoutExtension(item.EvaluatedInclude)}.Fakes.dll";
                                predictionContext.ReportInputFile(Path.Combine(fakesOutputPath, fakesAssemblyFileName));

                                if (!string.IsNullOrEmpty(outDir))
                                {
                                    predictionContext.ReportOutputFile(Path.Combine(outDir, fakesAssemblyFileName));
                                }
                            }
                        }
                    }
                }
            }
        }

        private static void ReportProjectReferenceOutput(
            IPredictionProject dependency,
            string outDir,
            ProjectPredictionContext predictionContext,
            Dictionary<string, ProjectReferenceContentInfo> projectReferenceContentByPath)
        {
            if (!projectReferenceContentByPath.TryGetValue(dependency.FullPath, out ProjectReferenceContentInfo contentInfo)
                || !contentInfo.HasCopiedContent)
            {
                return;
            }

            string targetPath = dependency.GetPropertyValue("TargetPath");
            if (string.IsNullOrEmpty(targetPath))
            {
                return;
            }

            string absoluteTargetPath = Path.IsPathRooted(targetPath)
                ? targetPath
                : Path.Combine(dependency.Directory, targetPath);
            predictionContext.ReportInputFile(absoluteTargetPath);

            if (string.IsNullOrEmpty(outDir))
            {
                return;
            }

            foreach (string explicitTargetPath in contentInfo.ExplicitTargetPaths)
            {
                predictionContext.ReportOutputFile(Path.Combine(outDir, explicitTargetPath));
            }

            if (contentInfo.UsesDefaultTargetPath)
            {
                string defaultTargetPath = Path.GetFileName(absoluteTargetPath);
                if (!contentInfo.ExplicitTargetPaths.Contains(defaultTargetPath))
                {
                    predictionContext.ReportOutputFile(Path.Combine(outDir, defaultTargetPath));
                }
            }
        }

        private static Dictionary<string, ProjectReferenceContentInfo> GetProjectReferenceContentByPath(IPredictionProject project)
        {
            var projectReferenceContentByPath = new Dictionary<string, ProjectReferenceContentInfo>(PathComparer.Instance);
            foreach (IPredictionItem projectReferenceItem in project.GetItems("ProjectReference"))
            {
                string projectReferencePath = projectReferenceItem.EvaluatedInclude;
                if (!Path.IsPathRooted(projectReferencePath))
                {
                    projectReferencePath = Path.Combine(project.Directory, projectReferencePath);
                }

                projectReferencePath = Path.GetFullPath(projectReferencePath);
                if (!projectReferenceContentByPath.TryGetValue(projectReferencePath, out ProjectReferenceContentInfo contentInfo))
                {
                    contentInfo = new ProjectReferenceContentInfo();
                    projectReferenceContentByPath.Add(projectReferencePath, contentInfo);
                }

                contentInfo.Add(projectReferenceItem);
            }

            return projectReferenceContentByPath;
        }

        private static void ReportCopyToOutputDirectoryItemsAsInputs(
            IPredictionProject project,
            string itemName,
            string outDir,
            ProjectPredictionContext predictionContext)
        {
            foreach (IPredictionItem item in project.GetItems(itemName))
            {
                if (item.ShouldCopyToOutputDirectory())
                {
                    // The item will be relative to the project instance passed in, not the current project instance, so make the path absolute.
                    predictionContext.ReportInputFile(Path.Combine(project.Directory, item.EvaluatedInclude));

                    if (!string.IsNullOrEmpty(outDir))
                    {
                        string targetPath = item.GetTargetPath();
                        if (!string.IsNullOrEmpty(targetPath))
                        {
                            predictionContext.ReportOutputFile(Path.Combine(outDir, targetPath));
                        }
                    }
                }
            }
        }

        private sealed class ProjectReferenceContentInfo
        {
            public bool HasCopiedContent { get; private set; }

            public bool UsesDefaultTargetPath { get; private set; }

            public HashSet<string> ExplicitTargetPaths { get; } = new(PathComparer.Instance);

            public void Add(IPredictionItem item)
            {
                bool copiesContent =
                    !item.GetMetadataValue("BuildReference").Equals("false", StringComparison.OrdinalIgnoreCase)
                    && item.GetMetadataValue("OutputItemType").Equals("Content", StringComparison.OrdinalIgnoreCase)
                    && item.ShouldCopyToOutputDirectory();
                if (!copiesContent)
                {
                    return;
                }

                HasCopiedContent = true;
                string targetPath = item.GetMetadataValue("TargetPath");
                if (!string.IsNullOrEmpty(targetPath))
                {
                    ExplicitTargetPaths.Add(targetPath);
                    return;
                }

                string link = item.GetMetadataValue("Link");
                if (!string.IsNullOrEmpty(link))
                {
                    ExplicitTargetPaths.Add(link);
                    return;
                }

                UsesDefaultTargetPath = true;
            }
        }
    }
}