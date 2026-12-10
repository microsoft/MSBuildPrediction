// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs based on AdditionalIncludeDirectories for items related to C++ source files.
    /// </summary>
    public class AdditionalIncludeDirectoriesPredictor : IProjectPredictor
    {
        // See Microsoft.CppCommon.targets for items which use AdditionalIncludeDirectories.
        internal const string ClCompileItemName = "ClCompile";
        internal const string FxCompileItemName = "FxCompile";
        internal const string MidlItemName = "Midl";
        internal const string ResourceCompileItemName = "ResourceCompile";

        internal const string ExcludedFromBuildMetadata = "ExcludedFromBuild";

        internal const string AdditionalIncludeDirectoriesMetadata = "AdditionalIncludeDirectories";

        private static readonly char[] IncludePathsSeparator = { ';' };

        /// <inheritdoc />
        public void PredictInputsAndOutputs(IPredictionProject project, ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to vcxproj files
            if (!project.FullPath.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // AdditionalIncludeDirectories are commonly added via an ItemDefinitionGroup, so use a HashSet to dedupe the repeats.
            var reportedIncludes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            ReportInputsForItemType(predictionContext, project, ClCompileItemName, reportedIncludes);
            ReportInputsForItemType(predictionContext, project, FxCompileItemName, reportedIncludes);
            ReportInputsForItemType(predictionContext, project, MidlItemName, reportedIncludes);
            ReportInputsForItemType(predictionContext, project, ResourceCompileItemName, reportedIncludes);
        }

        private void ReportInputsForItemType(ProjectPredictionContext predictionContext, IPredictionProject project, string itemType, HashSet<string> reportedIncludes)
        {
            IReadOnlyCollection<IPredictionItem> items = project.GetItems(itemType);
            if (items.Count == 0)
            {
                return;
            }

            foreach (IPredictionItem item in items)
            {
                if (item.GetMetadataValue(ExcludedFromBuildMetadata).Equals(bool.TrueString, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string[] additionalIncludeDirectories = item.GetMetadataValue(AdditionalIncludeDirectoriesMetadata)
                    .Split(IncludePathsSeparator, StringSplitOptions.RemoveEmptyEntries);
                foreach (string directory in additionalIncludeDirectories)
                {
                    string trimmedDirectory = directory.Trim();
                    if (!string.IsNullOrEmpty(trimmedDirectory) && reportedIncludes.Add(trimmedDirectory))
                    {
                        predictionContext.ReportInputDirectory(trimmedDirectory);
                    }
                }
            }
        }
    }
}