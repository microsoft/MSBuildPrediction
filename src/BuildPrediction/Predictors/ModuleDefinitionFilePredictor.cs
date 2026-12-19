// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Microsoft.Build.Execution;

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
        public void PredictInputsAndOutputs(ProjectInstance projectInstance, ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to vcxproj files
            if (!projectInstance.FullPath.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // ModuleDefinitionFile are commonly added via an ItemDefinitionGroup, so use a HashSet to dedupe the repeats.
            var reportedInputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            ReportInputsForItemType(predictionContext, projectInstance, LinkItemName, reportedInputs);
            ReportInputsForItemType(predictionContext, projectInstance, LibItemName, reportedInputs);
            ReportInputsForItemType(predictionContext, projectInstance, ImpLibItemName, reportedInputs);
        }

        private void ReportInputsForItemType(ProjectPredictionContext predictionContext, ProjectInstance projectInstance, string itemType, HashSet<string> reportedInputs)
        {
            if (!projectInstance.IsCppItemTypeConsumed(itemType))
            {
                return;
            }

            ICollection<ProjectItemInstance> items = projectInstance.GetItems(itemType);
            if (items.Count == 0)
            {
                return;
            }

            foreach (ProjectItemInstance item in items)
            {
                string moduleDefinitionFile = item.GetMetadataValue(ModuleDefinitionFileMetadata).Trim();
                if (!string.IsNullOrEmpty(moduleDefinitionFile) && reportedInputs.Add(moduleDefinitionFile))
                {
                    predictionContext.ReportInputFile(moduleDefinitionFile);
                }
            }
        }
    }
}