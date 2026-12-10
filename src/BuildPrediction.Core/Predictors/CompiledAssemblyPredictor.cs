// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts the compiled assembly output.
    /// </summary>
    public sealed class CompiledAssemblyPredictor : IProjectPredictor
    {
        internal const string IntermediateAssemblyItemName = "IntermediateAssembly";

        internal const string OutDirPropertyName = "OutDir";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            string outDir = project.GetPropertyValue(OutDirPropertyName);

            // The compiled assembly as output directly from the compiler.
            foreach (IPredictionItem item in project.GetItems(IntermediateAssemblyItemName))
            {
                var intermediateAssembly = item.EvaluatedInclude;
                predictionContext.ReportOutputFile(intermediateAssembly);

                // CopyFilesToOutputDirectory copies @(IntermediateAssembly) items to the output directory.
                if (!string.IsNullOrWhiteSpace(outDir))
                {
                    predictionContext.ReportOutputFile(Path.Combine(outDir, Path.GetFileName(intermediateAssembly)));
                }
            }
        }
    }
}