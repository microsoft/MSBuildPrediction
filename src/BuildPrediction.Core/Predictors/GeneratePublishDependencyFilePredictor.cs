// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction.Predictors;

/// <summary>
/// Makes predictions based on the GeneratePublishDependencyFile target.
/// </summary>
public sealed class GeneratePublishDependencyFilePredictor : IProjectPredictor
{
    internal const string PublishAotPropertyName = "PublishAot";
    internal const string PublishDirPropertyName = "PublishDir";
    internal const string PublishSingleFilePropertyName = "PublishSingleFile";
    internal const string SelfContainedPropertyName = "SelfContained";
    internal const string PreserveStoreLayoutPropertyName = "PreserveStoreLayout";
    internal const string PublishTrimmedPropertyName = "PublishTrimmed";
    internal const string RuntimeStorePackagesItemName = "RuntimeStorePackages";
    internal const string PackageReferenceItemName = "PackageReference";
    internal const string PrivateAssetsMetadataName = "PrivateAssets";
    internal const string PublishMetadataName = "Publish";
    internal const string PublishDepsFilePathPropertyName = "PublishDepsFilePath";
    internal const string ProjectDepsFileNamePropertyName = "ProjectDepsFileName";
    internal const string IntermediateOutputPathPropertyName = "IntermediateOutputPath";

    /// <inheritdoc/>
    public void PredictInputsAndOutputs(
        IPredictionProject project,
        ProjectPredictionContext predictionContext)
    {
        if (!project.GetPropertyValue(GenerateBuildDependencyFilePredictor.GenerateDependencyFilePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase)
            || ShouldUseBuildDependencyFile(project)
            || project.GetPropertyValue(PublishAotPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string projectAssetsFilePropertyName = project.GetPropertyValue(GenerateBuildDependencyFilePredictor.ProjectAssetsFilePropertyName);
        if (!string.IsNullOrEmpty(projectAssetsFilePropertyName))
        {
            predictionContext.ReportInputFile(projectAssetsFilePropertyName);
        }

        string publishDepsFilePath = GetEffectivePublishDepsFilePath(project);
        string intermediateDepsFilePath = !string.IsNullOrEmpty(publishDepsFilePath)
            ? publishDepsFilePath
            : project.GetPropertyValue(IntermediateOutputPathPropertyName) + project.GetPropertyValue(ProjectDepsFileNamePropertyName);
        if (!string.IsNullOrEmpty(intermediateDepsFilePath))
        {
            predictionContext.ReportOutputFile(intermediateDepsFilePath);
        }

        // Note: GetCopyToPublishDirectoryItemsGraphPredictor will predict the final (published) location for the publish deps file since that's the target which does that copy.
    }

    /// <summary>
    /// Determines the value of _UseBuildDependencyFile by emulating the behavior from the _ComputeUseBuildDependencyFile target (and the _ComputePackageReferencePublish target).
    /// </summary>
    internal static bool ShouldUseBuildDependencyFile(IPredictionProject project)
    {
        bool hasExcludeFromPublishPackageReference = false;
        foreach (IPredictionItem packageReference in project.GetItems(PackageReferenceItemName))
        {
            string packageReferencePublishMetadata = packageReference.GetMetadataValue(PublishMetadataName);
            if (packageReferencePublishMetadata.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                hasExcludeFromPublishPackageReference = true;
                break;
            }

            if (string.IsNullOrEmpty(packageReferencePublishMetadata)
                && packageReference.GetMetadataValue(PrivateAssetsMetadataName).Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                hasExcludeFromPublishPackageReference = true;
                break;
            }
        }

        bool trimRuntimeAssets = project.GetPropertyValue(PublishSingleFilePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase)
            && project.GetPropertyValue(SelfContainedPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
        return !hasExcludeFromPublishPackageReference
            && project.GetItems(RuntimeStorePackagesItemName).Count == 0
            && !project.GetPropertyValue(PreserveStoreLayoutPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase)
            && !project.GetPropertyValue(PublishTrimmedPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase)
            && !trimRuntimeAssets;
    }

    /// <summary>
    /// Calculates the effective value of $(PublishDepsFilePath). In unspecified, the default value is calculated inside the GeneratePublishDependencyFile target.
    /// </summary>
    /// <remarks>
    /// This can return null in the case of PublishSingleFile since the deps.json file is embedded within the single-file bundle.
    /// </remarks>
    internal static string GetEffectivePublishDepsFilePath(IPredictionProject project)
    {
        string publishDepsFilePath = project.GetPropertyValue(PublishDepsFilePathPropertyName);
        if (!string.IsNullOrEmpty(publishDepsFilePath))
        {
            return publishDepsFilePath;
        }

        if (!project.GetPropertyValue(PublishSingleFilePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return project.GetPropertyValue(PublishDirPropertyName) + project.GetPropertyValue(ProjectDepsFileNamePropertyName);
        }

        return null;
    }
}