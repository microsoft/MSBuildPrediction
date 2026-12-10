// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction.Predictors;

/// <summary>
/// Makes predictions based on the GenerateBuildDependencyFile target.
/// </summary>
public sealed class GenerateBuildDependencyFilePredictor : IProjectPredictor
{
    internal const string GenerateDependencyFilePropertyName = "GenerateDependencyFile";
    internal const string ProjectAssetsFilePropertyName = "ProjectAssetsFile";
    internal const string ProjectDepsFilePathPropertyName = "ProjectDepsFilePath";

    /// <inheritdoc/>
    public void PredictInputsAndOutputs(
        IPredictionProject project,
        ProjectPredictionContext predictionContext)
    {
        if (!project.GetPropertyValue(GenerateDependencyFilePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string projectAssetsFilePropertyName = project.GetPropertyValue(ProjectAssetsFilePropertyName);
        if (!string.IsNullOrEmpty(projectAssetsFilePropertyName))
        {
            predictionContext.ReportInputFile(projectAssetsFilePropertyName);
        }

        string projectDepsFilePath = project.GetPropertyValue(ProjectDepsFilePathPropertyName);
        if (!string.IsNullOrEmpty(projectDepsFilePath))
        {
            predictionContext.ReportOutputFile(projectDepsFilePath);
        }
    }
}