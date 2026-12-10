// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds EditorConfigFiles items as inputs.
    /// </summary>
    public sealed class EditorConfigFilesItemsPredictor : IProjectPredictor
    {
        internal const string EditorConfigFilesItemName = "EditorConfigFiles";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            foreach (IPredictionItem item in project.GetItems(EditorConfigFilesItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}