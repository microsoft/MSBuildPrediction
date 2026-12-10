// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs for Service Fabric projects based on the service manifest files (ServiceManifest.xml).
    /// </summary>
    public sealed class ServiceFabricServiceManifestPredictor : IProjectPredictor
    {
        internal const string ProjectReferenceItemName = "ProjectReference";

        internal const string ServicePackageRootFolderPropertyName = "ServicePackageRootFolder";

        internal const string ApplicationPackageRootFolderPropertyName = "ApplicationPackageRootFolder";

        internal const string ServiceManifestFileName = "ServiceManifest.xml";

        internal const string UpdateServiceFabricApplicationManifestEnabledPropertyName = "UpdateServiceFabricApplicationManifestEnabled";

        /// <inheritdoc/>
        public void PredictInputsAndOutputs(
            IPredictionProject project,
            ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to sfproj files
            if (!project.FullPath.EndsWith(".sfproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            /*
                From Microsoft.VisualStudio.Azure.Fabric.ApplicationProject.targets in the FixUpServiceFabricApplicationManifest target:
                  <ItemGroup>
                    <_ServiceManifestFullPath Include="@(ProjectReference -> '%(RootDir)%(Directory)$(ServicePackageRootFolder)\ServiceManifest.xml')" />
                  </ItemGroup>

                  <FindServiceManifests ApplicationPackageRootFolder="$(ApplicationPackageRootFolder)">
                    <Output TaskParameter="ServiceManifestFiles" ItemName="_ServiceManifestFullPath" />
                  </FindServiceManifests>

                Then it runs a cleanup util on @(_ServiceManifestFullPath), making them all inputs.
            */

            // FixUpServiceFabricApplicationManifest has a condition: '@(ProjectReference)' != '' AND '$(UpdateServiceFabricApplicationManifestEnabled)' == 'true'
            // Weirdly the target is skipped if there are no project references even if there are extra service manifests in the ApplicationPackageRootFolder
            var updateServiceFabricApplicationManifestEnabled = project.GetPropertyValue(UpdateServiceFabricApplicationManifestEnabledPropertyName);
            var projectReferenceItems = project.GetItems(ProjectReferenceItemName);
            if (projectReferenceItems.Count == 0 || !updateServiceFabricApplicationManifestEnabled.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var servicePackageRootFolder = project.GetPropertyValue(ServicePackageRootFolderPropertyName);
            foreach (var projectReferenceItem in projectReferenceItems)
            {
                // Equivalent of '%(RootDir)%(Directory)$(ServicePackageRootFolder)\ServiceManifest.xml'
                var projectReferenceRootDir = projectReferenceItem.GetMetadataValue("RootDir");
                var projectReferenceDirectory = projectReferenceItem.GetMetadataValue("Directory");
                var serviceManifestFile = projectReferenceRootDir + projectReferenceDirectory + servicePackageRootFolder + Path.DirectorySeparatorChar + ServiceManifestFileName;
                predictionContext.ReportInputFile(serviceManifestFile);
            }

            // The FindServiceManifests task simply enumerates the directories in $(ApplicationPackageRootFolder) looking for ServiceManifest.xml files.
            var applicationPackageRootFolder = project.GetPropertyValue(ApplicationPackageRootFolderPropertyName);
            if (!Path.IsPathRooted(applicationPackageRootFolder))
            {
                applicationPackageRootFolder = Path.Combine(project.Directory, applicationPackageRootFolder);
            }

            foreach (string directory in predictionContext.FileSystem.EnumerateDirectories(applicationPackageRootFolder))
            {
                string serviceManifestFile = Path.Combine(directory, ServiceManifestFileName);
                if (predictionContext.FileSystem.FileExists(serviceManifestFile))
                {
                    predictionContext.ReportInputFile(serviceManifestFile);
                }
            }
        }
    }
}