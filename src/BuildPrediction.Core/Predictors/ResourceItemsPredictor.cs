// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds Resource items as inputs, used by WPF applications.
    /// </summary>
    public sealed class ResourceItemsPredictor : IProjectPredictor
    {
        internal const string ResourceItemName = "Resource";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            foreach (IPredictionItem item in project.GetItems(ResourceItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}