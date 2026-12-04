// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Microsoft.Build.Execution;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Predicts inputs based on the C++ ContentFilesProjectOutputGroup target.
    /// </summary>
    public sealed class CppContentFilesProjectOutputGroupPredictor : IProjectPredictor
    {
        // See Microsoft.CppBuild.targets for items used in ContentFilesProjectOutputGroup.
        // We're avoiding items which already are included by other predictors (eg ClCompile), and items which aren't available at evaluation time (eg FxcOutputs).
        internal const string XmlItemName = "Xml";
        internal const string TextItemName = "Text";
        internal const string FontItemName = "Font";
        internal const string ObjectItemName = "Object";
        internal const string LibraryItemName = "Library";
        internal const string ManifestItemName = "Manifest";
        internal const string ImageItemName = "Image";
        internal const string MediaItemName = "Media";

        /// <inheritdoc />
        public void PredictInputsAndOutputs(ProjectInstance projectInstance, ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to vcxproj files
            if (!projectInstance.FullPath.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ReportInputsForItemType(predictionContext, projectInstance, XmlItemName);
            ReportInputsForItemType(predictionContext, projectInstance, TextItemName);
            ReportInputsForItemType(predictionContext, projectInstance, FontItemName);
            ReportInputsForItemType(predictionContext, projectInstance, ObjectItemName);
            ReportInputsForItemType(predictionContext, projectInstance, LibraryItemName);
            ReportInputsForItemType(predictionContext, projectInstance, ManifestItemName);
            ReportInputsForItemType(predictionContext, projectInstance, ImageItemName);
            ReportInputsForItemType(predictionContext, projectInstance, MediaItemName);
        }

        private void ReportInputsForItemType(ProjectPredictionContext predictionContext, ProjectInstance projectInstance, string itemType)
        {
            ICollection<ProjectItemInstance> items = projectInstance.GetItems(itemType);
            if (items.Count == 0)
            {
                return;
            }

            foreach (ProjectItemInstance item in items)
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}