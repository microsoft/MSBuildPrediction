// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs for Azure Cloud Service projects based on the service definition files (*.csdef) and service configuration files (*.cscfg).
    /// </summary>
    public sealed class AzureCloudServicePredictor : IProjectPredictor
    {
        internal const string ServiceConfigurationItemName = "ServiceConfiguration";

        internal const string ServiceDefinitionItemName = "ServiceDefinition";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to ccproj files
            if (!project.FullPath.EndsWith(".ccproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            foreach (IPredictionItem item in project.GetItems(ServiceConfigurationItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }

            foreach (IPredictionItem item in project.GetItems(ServiceDefinitionItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}