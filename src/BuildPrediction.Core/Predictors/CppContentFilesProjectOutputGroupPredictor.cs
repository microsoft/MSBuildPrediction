// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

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
        public void PredictInputsAndOutputs(IPredictionProject project, ProjectPredictionContext predictionContext)
        {
            // This predictor only applies to vcxproj files
            if (!project.FullPath.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ReportInputsForItemType(predictionContext, project, XmlItemName);
            ReportInputsForItemType(predictionContext, project, TextItemName);
            ReportInputsForItemType(predictionContext, project, FontItemName);
            ReportInputsForItemType(predictionContext, project, ObjectItemName);
            ReportInputsForItemType(predictionContext, project, LibraryItemName);
            ReportInputsForItemType(predictionContext, project, ManifestItemName);
            ReportInputsForItemType(predictionContext, project, ImageItemName);
            ReportInputsForItemType(predictionContext, project, MediaItemName);
        }

        private void ReportInputsForItemType(ProjectPredictionContext predictionContext, IPredictionProject project, string itemType)
        {
            IReadOnlyCollection<IPredictionItem> items = project.GetItems(itemType);
            if (items.Count == 0)
            {
                return;
            }

            foreach (IPredictionItem item in items)
            {
                predictionContext.ReportInputFile(item.EvaluatedInclude);
            }
        }
    }
}