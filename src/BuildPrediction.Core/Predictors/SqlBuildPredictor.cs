// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Makes predictions for the SqlBuild target for sqlproj projects.
    /// </summary>
    public sealed class SqlBuildPredictor : IProjectPredictor
    {
        internal const string BuildItemName = "Build";
        internal const string PostDeployItemName = "PostDeploy";
        internal const string PreDeployItemName = "PreDeploy";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to sqlproj files
            if (!project.FullPath.EndsWith(".sqlproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            foreach (IPredictionItem item in project.GetItems(BuildItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }

            foreach (IPredictionItem item in project.GetItems(PostDeployItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }

            foreach (IPredictionItem item in project.GetItems(PreDeployItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}