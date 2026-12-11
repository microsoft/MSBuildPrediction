// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace Microsoft.Build.Prediction.Predictors
{
    /// <summary>
    /// Finds unique project filenames and imports from transitive dependencies as inputs.
    /// </summary>
    public sealed class ProjectFileAndImportsGraphPredictor : IProjectGraphPredictor
    {
        /// <inheritdoc/>
        public void PredictInputsAndOutputs(IPredictionGraphNode projectGraphNode, ProjectPredictionContext predictionContext)
        {
            if (projectGraphNode.ProjectReferences.Count == 0)
            {
                return;
            }

            var seenGraphNodes = new HashSet<IPredictionGraphNode>(projectGraphNode.ProjectReferences);
            var graphNodesToProcess = new Queue<IPredictionGraphNode>(projectGraphNode.ProjectReferences);
            var seenInputPaths = new HashSet<string>(PathComparer.Instance);
            while (graphNodesToProcess.Count > 0)
            {
                IPredictionGraphNode currentNode = graphNodesToProcess.Dequeue();

                // Predict the project file itself and all its imports.
                if (seenInputPaths.Add(currentNode.Project.FullPath))
                {
                    predictionContext.ReportInputFile(currentNode.Project.FullPath);
                }

                foreach (string import in currentNode.Project.ImportPaths)
                {
                    if (seenInputPaths.Add(import))
                    {
                        predictionContext.ReportInputFile(import);
                    }
                }

                // Recurse transitively
                foreach (IPredictionGraphNode projectReference in currentNode.ProjectReferences)
                {
                    if (seenGraphNodes.Add(projectReference))
                    {
                        graphNodesToProcess.Enqueue(projectReference);
                    }
                }
            }
        }
    }
}