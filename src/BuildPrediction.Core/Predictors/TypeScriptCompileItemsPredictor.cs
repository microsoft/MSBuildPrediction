// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds TypeScriptCompile items as inputs.
    /// </summary>
    public sealed class TypeScriptCompileItemsPredictor : IProjectPredictor
    {
        internal const string TypeScriptCompileItemName = "TypeScriptCompile";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            foreach (IPredictionItem item in project.GetItems(TypeScriptCompileItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}