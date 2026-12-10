// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs based on ModuleDefinitionFile metadata for items related to C++ linking.
    /// </summary>
    public class ModuleDefinitionFilePredictor : IProjectPredictor
    {
        // See Microsoft.CppCommon.targets for items which use ModuleDefinitionFile.
        internal const string LinkItemName = "Link";
        internal const string LibItemName = "Lib";
        internal const string ImpLibItemName = "ImpLib";

        internal const string ModuleDefinitionFileMetadata = "ModuleDefinitionFile";

        /// <inheritdoc />
        public void PredictInputsAndOutputs(IPredictionProject project, ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to vcxproj files
            if (!project.FullPath.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // ModuleDefinitionFile are commonly added via an ItemDefinitionGroup, so use a HashSet to dedupe the repeats.
            var reportedInputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            ReportInputsForItemType(predictionContext, project, LinkItemName, reportedInputs);
            ReportInputsForItemType(predictionContext, project, LibItemName, reportedInputs);
            ReportInputsForItemType(predictionContext, project, ImpLibItemName, reportedInputs);
        }

        private void ReportInputsForItemType(ProjectPredictionContext predictionContext, IPredictionProject project, string itemType, HashSet<string> reportedInputs)
        {
            IReadOnlyCollection<IPredictionItem> items = project.GetItems(itemType);
            if (items.Count == 0)
            {
                return;
            }

            foreach (IPredictionItem item in items)
            {
                string moduleDefinitionFile = item.GetMetadataValue(ModuleDefinitionFileMetadata).Trim();
                if (!string.IsNullOrEmpty(moduleDefinitionFile) && reportedInputs.Add(moduleDefinitionFile))
                {
                    predictionContext.ReportInputDirectory(moduleDefinitionFile);
                }
            }
        }
    }
}