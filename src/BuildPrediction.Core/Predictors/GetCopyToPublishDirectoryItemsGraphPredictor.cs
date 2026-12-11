// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts files copied by the GetCopyToPublishDirectoryItems target.
    /// </summary>
    public sealed class GetCopyToPublishDirectoryItemsGraphPredictor : IProjectGraphPredictor
    {
        internal const string PublishDirPropertyName = "PublishDir";

        internal const string SupportsDeployOnBuildPropertyName = "SupportsDeployOnBuild";
        internal const string DeployOnBuildPropertyName = "DeployOnBuild";

        internal const string CopyToPublishDirectoryMetadataName = "CopyToPublishDirectory";

        internal const string PublishTargetName = "Publish";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(IPredictionGraphNode projectGraphNode, ProjectPredictionContext predictionContext)
        {
            if (IsPublishing(projectGraphNode.Project))
            {
                string publishDir = projectGraphNode.Project.GetPropertyValue(PublishDirPropertyName);
                PredictInputsAndOutputs(projectGraphNode, publishDir, predictionContext);
            }
        }

        internal static void PredictInputsAndOutputs(
            IPredictionGraphNode projectGraphNode,
            string publishDir,
            ProjectPredictionContext predictionContext)
        {
            ReportCopyToPublishDirectoryItems(projectGraphNode.Project, publishDir, predictionContext);

            // Note that GetCopyToPublishDirectoryItems effectively only is able to go one project reference deep despite appearing recursive for the same reasons as GetCopyToOutputDirectoryItems.
            // See: https://github.com/dotnet/sdk/blob/master/src/Tasks/Microsoft.NET.Build.Tasks/targets/Microsoft.NET.Publish.targets
            foreach (IPredictionGraphNode dependency in projectGraphNode.ProjectReferences)
            {
                ReportCopyToPublishDirectoryItems(dependency.Project, publishDir, predictionContext);
            }
        }

        private static bool IsPublishing(IPredictionProject project)
        {
            // Check whether the project will publish as part of the build
            if (project.GetPropertyValue(SupportsDeployOnBuildPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase)
                && project.GetPropertyValue(DeployOnBuildPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Check whether the project specified the Publish target as a default target
            foreach (string defaultTarget in project.DefaultTargets)
            {
                if (defaultTarget.Equals(PublishTargetName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            // Publish does not happen by default.
            return false;
        }

        private static void ReportCopyToPublishDirectoryItems(
            IPredictionProject project,
            string publishDir,
            ProjectPredictionContext predictionContext)
        {
            // Process each item type considered in GetCopyToPublishDirectoryItems. Yes, Compile is considered.
            ReportCopyToPublishDirectoryItems(project, ContentItemsPredictor.ContentItemName, publishDir, predictionContext);
            ReportCopyToPublishDirectoryItems(project, ContentItemsPredictor.ContentWithTargetPathItemName, publishDir, predictionContext);
            ReportCopyToPublishDirectoryItems(project, EmbeddedResourceItemsPredictor.EmbeddedResourceItemName, publishDir, predictionContext);
            ReportCopyToPublishDirectoryItems(project, CompileItemsPredictor.CompileItemName, publishDir, predictionContext);
            ReportCopyToPublishDirectoryItems(project, NoneItemsPredictor.NoneItemName, publishDir, predictionContext);

            // Process items added by AddDepsJsonAndRuntimeConfigToPublishItemsForReferencingProjects
            bool hasRuntimeOutput = project.GetPropertyValue(GetCopyToOutputDirectoryItemsGraphPredictor.HasRuntimeOutputPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
            if (hasRuntimeOutput)
            {
                if (project.GetPropertyValue(GenerateBuildDependencyFilePredictor.GenerateDependencyFilePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    if (GeneratePublishDependencyFilePredictor.ShouldUseBuildDependencyFile(project))
                    {
                        string projectDepsFilePath = project.GetPropertyValue(GenerateBuildDependencyFilePredictor.ProjectDepsFilePathPropertyName);
                        if (!string.IsNullOrEmpty(projectDepsFilePath))
                        {
                            predictionContext.ReportInputFile(projectDepsFilePath);

                            if (!string.IsNullOrEmpty(publishDir))
                            {
                                predictionContext.ReportOutputFile(Path.Combine(publishDir, Path.GetFileName(projectDepsFilePath)));
                            }
                        }
                    }
                    else
                    {
                        string publishDepsFilePath = GeneratePublishDependencyFilePredictor.GetEffectivePublishDepsFilePath(project);
                        if (!string.IsNullOrEmpty(publishDepsFilePath))
                        {
                            predictionContext.ReportInputFile(publishDepsFilePath);

                            if (!string.IsNullOrEmpty(publishDir))
                            {
                                predictionContext.ReportOutputFile(Path.Combine(publishDir, Path.GetFileName(publishDepsFilePath)));
                            }
                        }
                    }
                }

                if (project.GetPropertyValue(GenerateRuntimeConfigurationFilesPredictor.GenerateRuntimeConfigurationFilesPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    string projectRuntimeConfigFilePath = project.GetPropertyValue(GenerateRuntimeConfigurationFilesPredictor.ProjectRuntimeConfigFilePathPropertyName);
                    if (!string.IsNullOrEmpty(projectRuntimeConfigFilePath))
                    {
                        predictionContext.ReportInputFile(projectRuntimeConfigFilePath);

                        if (!string.IsNullOrEmpty(publishDir))
                        {
                            predictionContext.ReportOutputFile(Path.Combine(publishDir, Path.GetFileName(projectRuntimeConfigFilePath)));
                        }
                    }
                }
            }
        }

        private static void ReportCopyToPublishDirectoryItems(
            IPredictionProject project,
            string itemName,
            string publishDir,
            ProjectPredictionContext predictionContext)
        {
            foreach (IPredictionItem item in project.GetItems(itemName))
            {
                if (item.ShouldCopyToPublishDirectory())
                {
                    // The item will be relative to the project instance passed in, not the current project instance, so make the path absolute.
                    predictionContext.ReportInputFile(Path.Combine(project.Directory, item.EvaluatedInclude));

                    if (!string.IsNullOrEmpty(publishDir))
                    {
                        string targetPath = item.GetTargetPath();
                        if (!string.IsNullOrEmpty(targetPath))
                        {
                            predictionContext.ReportOutputFile(Path.Combine(publishDir, targetPath));
                        }
                    }
                }
            }
        }
    }
}