// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds XamlAppDef items as inputs, used for xaml compilation.
    /// </summary>
    public sealed class XamlAppDefPredictor : IProjectPredictor
    {
        internal const string OutDirPropertyName = "OutDir";
        internal const string XamlAppDefItemName = "XamlAppDef";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            string outDir = project.GetPropertyValue(OutDirPropertyName);

            foreach (IPredictionItem item in project.GetItems(XamlAppDefItemName))
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);

                // The GetCopyToOutputDirectoryXamlAppDefs target mimics GetCopyToOutputDirectoryItems for XamlAppDef items.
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