// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts the compiled ref assembly output.
    /// </summary>
    public sealed class RefAssemblyPredictor : IProjectPredictor
    {
        internal const string IntermediateRefAssemblyItemName = "IntermediateRefAssembly";

        internal const string TargetRefPathPropertyName = "TargetRefPath";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // The compiled ref assembly as output directly from the compiler.
            foreach (IPredictionItem item in project.GetItems(IntermediateRefAssemblyItemName))
            {
                predictionContext.ReportOutputFile(item.EvaluatedInclude);
            }

            // CopyFilesToOutputDirectory copies @(IntermediateRefAssembly) items to the output directory.
            // It uses $(TargetRefPath) directly rather than an item.
            string targetRefPath = project.GetPropertyValue(TargetRefPathPropertyName);
            if (!string.IsNullOrWhiteSpace(targetRefPath))
            {
                predictionContext.ReportOutputFile(targetRefPath);
            }
        }
    }
}