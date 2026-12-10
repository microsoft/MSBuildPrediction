// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs for Win32 manifest, ClickOnce application and deployment manifests, or a native manifest.
    /// </summary>
    /// <remarks>
    /// This logic is based on the GenerateManifests Target in Microsoft.Common.CurrentVersion.targets.
    /// See: https://github.com/microsoft/msbuild/blob/master/src/Tasks/Microsoft.Common.CurrentVersion.targets.
    /// </remarks>
    public sealed class ManifestsPredictor : IProjectPredictor
    {
        internal const string ApplicationManifestPropertyName = "ApplicationManifest";

        internal const string BaseApplicationManifestItemName = "BaseApplicationManifest";

        internal const string NoneItemName = "None";

        internal const string ManifestExtension = ".manifest";

        internal const string GenerateClickOnceManifestsPropertyName = "GenerateClickOnceManifests";

        internal const string OutputTypePropertyName = "OutputType";

        internal const string AssemblyNamePropertyName = "AssemblyName";

        internal const string TargetFileNamePropertyName = "TargetFileName";

        internal const string IntermediateOutputPathPropertyName = "IntermediateOutputPath";

        internal const string OutDirPropertyName = "OutDir";

        internal const string HostInBrowserPropertyName = "HostInBrowser";

        internal const string TargetZonePropertyName = "TargetZone";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(IPredictionProject project, ProjectPredictionContext predictionContext)
        {
            // Non-ClickOnce applications use $(Win32Manifest) as an input to CSC, and the _SetEmbeddedWin32ManifestProperties target sets $(Win32Manifest) = $(ApplicationManifest).
            // ClickOnce applications don't use $(Win32Manifest) but do use $(ApplicationManifest) as an input anyway, so just always consider it an input.
            string applicationManifest = project.GetPropertyValue(ApplicationManifestPropertyName);
            if (!string.IsNullOrEmpty(applicationManifest))
            {
                predictionContext.ReportInputFile(applicationManifest);
            }

            // ClickOnce applications
            if (project.GetPropertyValue(GenerateClickOnceManifestsPropertyName).Equals(bool.TrueString, StringComparison.OrdinalIgnoreCase))
            {
                // $(_DeploymentBaseManifest) is an input to the GenerateApplicationManifest target/task, which in the _SetExternalWin32ManifestProperties
                // target is defined as $(ApplicationManifest) if it's set, which we've already predicted as an input above.
                if (string.IsNullOrEmpty(applicationManifest))
                {
                    // If $(ApplicationManifest) isn't set, $(_DeploymentBaseManifest) is set to @(_DeploymentBaseManifestWithTargetPath), which in the AssignTargetPaths target
                    // is set to @(BaseApplicationManifest) if any or @(None) items with the '.manifest' extension otherwise.
                    var baseApplicationManifests = project.GetItems(BaseApplicationManifestItemName);
                    if (baseApplicationManifests.Count > 0)
                    {
                        foreach (IPredictionItem item in baseApplicationManifests)
                        {
                            predictionContext.ReportInputFile(item.EvaluatedInclude);
                        }
                    }
                    else
                    {
                        var none = project.GetItems(NoneItemName);
                        foreach (IPredictionItem item in none)
                        {
                            if (item.EvaluatedInclude.EndsWith(ManifestExtension, StringComparison.OrdinalIgnoreCase))
                            {
                                predictionContext.ReportInputFile(item.EvaluatedInclude);
                            }
                        }
                    }
                }

                // Application manifest
                var applicationManifestName = project.GetPropertyValue(OutputTypePropertyName).Equals("library", StringComparison.OrdinalIgnoreCase)
                    ? "Native." + project.GetPropertyValue(AssemblyNamePropertyName) + ManifestExtension
                    : project.GetPropertyValue(TargetFileNamePropertyName) + ManifestExtension;
                predictionContext.ReportOutputFile(project.GetPropertyValue(IntermediateOutputPathPropertyName) + applicationManifestName);
                predictionContext.ReportOutputFile(project.GetPropertyValue(OutDirPropertyName) + applicationManifestName);

                // Deployment manifest
                var deploymentManifestName = project.GetPropertyValue(HostInBrowserPropertyName).Equals(bool.TrueString, StringComparison.OrdinalIgnoreCase)
                    ? project.GetPropertyValue(AssemblyNamePropertyName) + ".xbap"
                    : project.GetPropertyValue(AssemblyNamePropertyName) + ".application";
                predictionContext.ReportOutputFile(project.GetPropertyValue(IntermediateOutputPathPropertyName) + deploymentManifestName);
                predictionContext.ReportOutputFile(project.GetPropertyValue(OutDirPropertyName) + deploymentManifestName);

                // Intermediate Trust info file
                if (!string.IsNullOrEmpty(project.GetPropertyValue(TargetZonePropertyName)))
                {
                    predictionContext.ReportOutputFile(project.GetPropertyValue(IntermediateOutputPathPropertyName) + project.GetPropertyValue(TargetFileNamePropertyName) + ".TrustInfo.xml");
                }
            }
        }
    }
}