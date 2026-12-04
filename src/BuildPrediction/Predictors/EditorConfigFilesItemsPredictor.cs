// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Build.Execution;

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
            ProjectInstance projectInstance,
            ProjectPredictionContext predictionContext)
        {
            foreach (ProjectItemInstance item in projectInstance.GetItems(EditorConfigFilesItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}