// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using Microsoft.Build.Execution;
using Microsoft.Build.Graph;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// Runs predictors on MSBuild's evaluation: <see cref="ProjectInstance"/>s and <see cref="ProjectGraph"/>s.
    /// </summary>
    public static class MSBuildPredictionExtensions
    {
        /// <summary>Gets a project instance as an <see cref="IPredictionProject"/>.</summary>
        /// <param name="projectInstance">The evaluated project.</param>
        /// <returns>The project.</returns>
        public static IPredictionProject ToPredictionProject(this ProjectInstance projectInstance)
            => new ProjectInstancePredictionProject(projectInstance);

        /// <summary>Gets a project graph's nodes as <see cref="IPredictionGraphNode"/>s.</summary>
        /// <param name="projectGraph">The graph.</param>
        /// <returns>The nodes, which are <see cref="ProjectGraphPredictionNode"/>s.</returns>
        public static IReadOnlyCollection<IPredictionGraphNode> ToPredictionGraph(this ProjectGraph projectGraph)
        {
            projectGraph.ThrowIfNull(nameof(projectGraph));
            var nodes = new Dictionary<ProjectGraphNode, ProjectGraphPredictionNode>(projectGraph.ProjectNodes.Count);
            foreach (ProjectGraphNode node in projectGraph.ProjectNodes)
            {
                nodes.Add(node, new ProjectGraphPredictionNode(node));
            }

            foreach (KeyValuePair<ProjectGraphNode, ProjectGraphPredictionNode> node in nodes)
            {
                foreach (ProjectGraphNode reference in node.Key.ProjectReferences)
                {
                    node.Value.AddProjectReference(nodes[reference]);
                }
            }

            return nodes.Values;
        }

        /// <summary>Gets the <see cref="ProjectInstance"/> of a project, if it's MSBuild's.</summary>
        /// <param name="project">The project.</param>
        /// <returns>The project instance, or null if <paramref name="project"/> isn't a <see cref="ProjectInstancePredictionProject"/>.</returns>
        public static ProjectInstance GetProjectInstance(this IPredictionProject project)
            => (project as ProjectInstancePredictionProject)?.ProjectInstance;

        /// <summary>Gets the <see cref="ProjectGraphNode"/> of a node, if it's MSBuild's.</summary>
        /// <param name="node">The node.</param>
        /// <returns>The graph node, or null if <paramref name="node"/> isn't a <see cref="ProjectGraphPredictionNode"/>.</returns>
        public static ProjectGraphNode GetProjectGraphNode(this IPredictionGraphNode node)
            => (node as ProjectGraphPredictionNode)?.ProjectGraphNode;

        /// <summary>Executes all predictors against a project instance.</summary>
        /// <param name="executor">The executor.</param>
        /// <param name="projectInstance">The evaluated project.</param>
        /// <returns>The predictions.</returns>
        public static ProjectPredictions PredictInputsAndOutputs(this ProjectPredictionExecutor executor, ProjectInstance projectInstance)
            => executor.ThrowIfNull(nameof(executor)).PredictInputsAndOutputs(projectInstance.ThrowIfNull(nameof(projectInstance)).ToPredictionProject());

        /// <summary>Executes all predictors against a project instance.</summary>
        /// <param name="executor">The executor.</param>
        /// <param name="projectInstance">The evaluated project.</param>
        /// <param name="projectPredictionCollector">The collector, which receives a <see cref="ProjectInstancePredictionProject"/> (see <see cref="GetProjectInstance"/>).</param>
        public static void PredictInputsAndOutputs(this ProjectPredictionExecutor executor, ProjectInstance projectInstance, IProjectPredictionCollector projectPredictionCollector)
            => executor.ThrowIfNull(nameof(executor)).PredictInputsAndOutputs(projectInstance.ThrowIfNull(nameof(projectInstance)).ToPredictionProject(), projectPredictionCollector);

        /// <summary>Executes all project and graph predictors against the projects of a graph.</summary>
        /// <param name="executor">The executor.</param>
        /// <param name="projectGraph">The graph.</param>
        /// <returns>The predictions, by <see cref="ProjectGraphPredictionNode"/> (see <see cref="GetProjectGraphNode"/>).</returns>
        public static ProjectGraphPredictions PredictInputsAndOutputs(this ProjectGraphPredictionExecutor executor, ProjectGraph projectGraph)
            => executor.ThrowIfNull(nameof(executor)).PredictInputsAndOutputs(projectGraph.ToPredictionGraph());

        /// <summary>Executes all project and graph predictors against the projects of a graph.</summary>
        /// <param name="executor">The executor.</param>
        /// <param name="projectGraph">The graph.</param>
        /// <param name="projectPredictionCollector">The collector, which receives <see cref="ProjectInstancePredictionProject"/>s (see <see cref="GetProjectInstance"/>).</param>
        public static void PredictInputsAndOutputs(this ProjectGraphPredictionExecutor executor, ProjectGraph projectGraph, IProjectPredictionCollector projectPredictionCollector)
            => executor.ThrowIfNull(nameof(executor)).PredictInputsAndOutputs(projectGraph.ToPredictionGraph(), projectPredictionCollector);
    }
}