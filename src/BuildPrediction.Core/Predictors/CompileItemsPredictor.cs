// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds Compile items, typically but not necessarily always from csproj files, as inputs.
    /// </summary>
    public sealed class CompileItemsPredictor : IProjectPredictor
    {
        internal const string OutDirPropertyName = "OutDir";
        internal const string CompileItemName = "Compile";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            string outDir = project.GetPropertyValue(OutDirPropertyName);

            foreach (IPredictionItem item in project.GetItems(CompileItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);

                // Yes, weirdly Compile items participate in GetCopyToOutputDirectoryItems.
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