// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds project filename and imports, as inputs.
    /// </summary>
    public sealed class ProjectFileAndImportsPredictor : IProjectPredictor
    {
        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            predictionContext.ReportInputFile(project.FullPath);
            foreach (string importPath in project.ImportPaths)
            {
                predictionContext.ReportInputFile(importPath);
            }
        }
    }
}