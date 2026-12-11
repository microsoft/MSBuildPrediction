// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts the symbols file output.
    /// </summary>
    public sealed class SymbolsFilePredictor : IProjectPredictor
    {
        internal const string DebugSymbolsIntermediatePathItemName = "_DebugSymbolsIntermediatePath";

        internal const string DebugSymbolsOutputPathItemName = "_DebugSymbolsOutputPath";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // The symbols file as output directly from the compiler.
            foreach (IPredictionItem item in project.GetItems(DebugSymbolsIntermediatePathItemName))
            {
                predictionContext.ReportOutputFile(item.EvaluatedInclude);
            }

            // CopyFilesToOutputDirectory copies @(_DebugSymbolsIntermediatePath) items to the output directory using a different item group.
            foreach (IPredictionItem item in project.GetItems(DebugSymbolsOutputPathItemName))
            {
                predictionContext.ReportOutputFile(item.EvaluatedInclude);
            }
        }
    }
}