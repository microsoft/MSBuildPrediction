// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds VSCTCompile items as inputs, used by the Visual Studio Sdk.
    /// </summary>
    public sealed class VSCTCompileItemsPredictor : IProjectPredictor
    {
        internal const string VSCTCompileItemName = "VSCTCompile";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            foreach (IPredictionItem item in project.GetItems(VSCTCompileItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}