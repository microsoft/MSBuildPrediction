// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs and outputs when using the built-in feature of the Sdk to create a NuGet package during the build.
    /// </summary>
    public sealed class GeneratePackageOnBuildPredictor : IProjectPredictor
    {
        internal const string GeneratePackageOnBuildPropertyName = "GeneratePackageOnBuild";

        internal const string IsPackablePropertyName = "IsPackable";

        internal const string PackageIdPropertyName = "PackageId";

        internal const string PackageVersionPropertyName = "PackageVersion";

        internal const string PackageOutputPathPropertyName = "PackageOutputPath";

        internal const string OutputPathPropertyName = "OutputPath";

        internal const string OutputFileNamesWithoutVersionPropertyName = "OutputFileNamesWithoutVersion";

        internal const string NuspecOutputPathPropertyName = "NuspecOutputPath";

        internal const string IncludeSourcePropertyName = "IncludeSource";

        internal const string IncludeSymbolsPropertyName = "IncludeSymbols";

        internal const string SymbolPackageFormatPropertyName = "SymbolPackageFormat";

        internal const string NuspecFilePropertyName = "NuspecFile";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // This is based on NuGet.Build.Tasks.Pack.targets and GetPackOutputItemsTask
            // See: https://github.com/NuGet/NuGet.Client/blob/dev/src/NuGet.Core/NuGet.Build.Tasks.Pack/NuGet.Build.Tasks.Pack.targets
            // See: https://github.com/NuGet/NuGet.Client/blob/dev/src/NuGet.Core/NuGet.Build.Tasks.Pack/GetPackOutputItemsTask.cs
            var generatePackageOnBuild = project.GetPropertyValue(GeneratePackageOnBuildPropertyName);
            if (!generatePackageOnBuild.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var isPackable = project.GetPropertyValue(IsPackablePropertyName);
            if (!isPackable.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var packageId = project.GetPropertyValue(PackageIdPropertyName);
            var packageVersion = project.GetPropertyValue(PackageVersionPropertyName);
            var packageOutputPath = project.GetPropertyValue(PackageOutputPathPropertyName);
            var nuspecOutputPath = project.GetPropertyValue(NuspecOutputPathPropertyName);
            var includeSource = project.GetPropertyValue(IncludeSourcePropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
            var includeSymbols = project.GetPropertyValue(IncludeSymbolsPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);
            var outputFileNamesWithoutVersion = project.GetPropertyValue(OutputFileNamesWithoutVersionPropertyName).Equals("true", StringComparison.OrdinalIgnoreCase);

            var symbolPackageFormat = project.GetPropertyValue(SymbolPackageFormatPropertyName);

            // PackageOutputPath defaults to OutputPath in the _CalculateInputsOutputsForPack target, not statically.
            if (string.IsNullOrEmpty(packageOutputPath))
            {
                packageOutputPath = project.GetPropertyValue(OutputPathPropertyName);
            }

            // All params are effectively required
            if (!string.IsNullOrEmpty(packageId)
                && !string.IsNullOrEmpty(packageVersion)
                && !string.IsNullOrEmpty(packageOutputPath)
                && !string.IsNullOrEmpty(nuspecOutputPath)
                && !string.IsNullOrEmpty(symbolPackageFormat))
            {
                var fileBaseName = outputFileNamesWithoutVersion ? packageId : $"{packageId}.{packageVersion}";

                // Nuspec files can also be provided instead of generated, in which case we should treat it like an input, not an output.
                var nuspecFile = project.GetPropertyValue(NuspecFilePropertyName);

                predictionContext.ReportOutputFile(Path.Combine(packageOutputPath, fileBaseName + ".nupkg"));
                if (string.IsNullOrEmpty(nuspecFile))
                {
                    predictionContext.ReportOutputFile(Path.Combine(nuspecOutputPath, fileBaseName + ".nuspec"));
                }
                else
                {
                    predictionContext.ReportInputFile(nuspecFile);
                }

                if (includeSource || includeSymbols)
                {
                    predictionContext.ReportOutputFile(Path.Combine(packageOutputPath, fileBaseName + (symbolPackageFormat.Equals("snupkg", StringComparison.OrdinalIgnoreCase) ? ".snupkg" : ".symbols.nupkg")));
                    if (string.IsNullOrEmpty(nuspecFile))
                    {
                        predictionContext.ReportOutputFile(Path.Combine(nuspecOutputPath, fileBaseName + ".symbols.nuspec"));
                    }
                }
            }
        }
    }
}