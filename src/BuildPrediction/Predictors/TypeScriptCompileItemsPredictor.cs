// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Build.Execution;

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
            ProjectInstance projectInstance,
            ProjectPredictionContext predictionContext)
        {
            foreach (ProjectItemInstance item in projectInstance.GetItems(TypeScriptCompileItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}