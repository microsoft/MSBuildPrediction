// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds EmbeddedResource items as inputs.
    /// </summary>
    public sealed class EmbeddedResourceItemsPredictor : IProjectPredictor
    {
        internal const string OutDirPropertyName = "OutDir";
        internal const string EmbeddedResourceItemName = "EmbeddedResource";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            string outDir = project.GetPropertyValue(OutDirPropertyName);

            foreach (IPredictionItem item in project.GetItems(EmbeddedResourceItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);

                if (!string.IsNullOrEmpty(outDir) && item.ShouldCopyToOutputDirectory())
                {
                    string targetPath = item.GetTargetPath();
                    if (!string.IsNullOrEmpty(targetPath))
                    {
                        predictionContext.ReportOutputFile(Path.Combine(outDir, targetPath));
                    }
                }
            }
        }
    }
}