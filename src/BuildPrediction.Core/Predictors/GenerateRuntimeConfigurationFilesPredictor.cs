// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;

namespace Microsoft.Build.Prediction.Predictors;

/// <summary>
/// Makes predictions based on the GenerateRuntimeConfigurationFiles target.
/// </summary>
public sealed class GenerateRuntimeConfigurationFilesPredictor : IProjectPredictor
{
    internal const string GenerateRuntimeConfigurationFilesPropertyName = "GenerateRuntimeConfigurationFiles";
    internal const string UserRuntimeConfigPropertyName = "UserRuntimeConfig";
    internal const string ProjectRuntimeConfigFilePathPropertyName = "ProjectRuntimeConfigFilePath";
    internal const string ProjectRuntimeConfigDevFilePathPropertyName = "ProjectRuntimeConfigDevFilePath";

    /// <inheritdoc/>
    public void PredictInputsAndOutputs(
        IPredictionProject project,
        ProjectPredictionContext predictionContext)
    {
        if (!project.GetPropertyValue(GenerateRuntimeConfigurationFilesPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string userRuntimeConfig = project.GetPropertyValue(UserRuntimeConfigPropertyName);
        if (!string.IsNullOrEmpty(userRuntimeConfig))
        {
            string userRuntimeConfigFullPath = Path.Combine(project.Directory, userRuntimeConfig);
            if (predictionContext.FileSystem.FileExists(userRuntimeConfigFullPath))
            {
                predictionContext.ReportInputFile(userRuntimeConfigFullPath);
            }
        }

        string projectRuntimeConfigFilePath = project.GetPropertyValue(ProjectRuntimeConfigFilePathPropertyName);
        if (!string.IsNullOrEmpty(projectRuntimeConfigFilePath))
        {
            predictionContext.ReportOutputFile(projectRuntimeConfigFilePath);
        }

        string projectRuntimeConfigDevFilePath = project.GetPropertyValue(ProjectRuntimeConfigDevFilePathPropertyName);
        if (!string.IsNullOrEmpty(projectRuntimeConfigDevFilePath))
        {
            predictionContext.ReportOutputFile(projectRuntimeConfigDevFilePath);
        }
    }
}