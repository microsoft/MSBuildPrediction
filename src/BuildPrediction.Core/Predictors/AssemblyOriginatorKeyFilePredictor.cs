// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs for the key file used for strong naming.
    /// </summary>
    public sealed class AssemblyOriginatorKeyFilePredictor : IProjectPredictor
    {
        internal const string SignAssemblyPropertyName = "SignAssembly";

        internal const string AssemblyOriginatorKeyFilePropertyName = "AssemblyOriginatorKeyFile";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // The key file is only an input when signing is enabled.
            var signAssembly = project.GetPropertyValue(SignAssemblyPropertyName);
            if (!signAssembly.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var assemblyOriginatorKeyFile = project.GetPropertyValue(AssemblyOriginatorKeyFilePropertyName);
            if (!string.IsNullOrEmpty(assemblyOriginatorKeyFile))
            {
                predictionContext.ReportInputFile(assemblyOriginatorKeyFile);
            }
        }
    }
}