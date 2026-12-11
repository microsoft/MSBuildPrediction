// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// A collector of a graph's predictions, by node.
    /// </summary>
    internal sealed class DefaultProjectGraphPredictionCollector : IProjectPredictionCollector
    {
        private readonly Dictionary<IPredictionProject, DefaultProjectPredictionCollector> _collectorByProject;

        public DefaultProjectGraphPredictionCollector(IReadOnlyCollection<IPredictionGraphNode> projectGraphNodes)
        {
            var predictionsPerNode = new Dictionary<IPredictionGraphNode, ProjectPredictions>(projectGraphNodes.Count);
            GraphPredictions = new ProjectGraphPredictions(predictionsPerNode);

            _collectorByProject = new Dictionary<IPredictionProject, DefaultProjectPredictionCollector>(projectGraphNodes.Count);
            foreach (IPredictionGraphNode projectGraphNode in projectGraphNodes)
            {
                var collector = new DefaultProjectPredictionCollector();
                predictionsPerNode.Add(projectGraphNode, collector.Predictions);
                _collectorByProject.Add(projectGraphNode.Project, collector);
            }
        }

        internal ProjectGraphPredictions GraphPredictions { get; }

        public void AddInputFile(string path, IPredictionProject project, string predictorName) => GetProjectCollector(project).AddInputFile(path, project, predictorName);

        public void AddInputDirectory(string path, IPredictionProject project, string predictorName) => GetProjectCollector(project).AddInputDirectory(path, project, predictorName);

        public void AddOutputFile(string path, IPredictionProject project, string predictorName) => GetProjectCollector(project).AddOutputFile(path, project, predictorName);

        public void AddOutputDirectory(string path, IPredictionProject project, string predictorName) => GetProjectCollector(project).AddOutputDirectory(path, project, predictorName);

        private DefaultProjectPredictionCollector GetProjectCollector(IPredictionProject project)
        {
            if (!_collectorByProject.TryGetValue(project, out DefaultProjectPredictionCollector collector))
            {
                throw new InvalidOperationException("Prediction collected for a project not in the graph");
            }

            return collector;
        }
    }
}