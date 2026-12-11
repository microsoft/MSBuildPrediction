// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using Microsoft.Build.Graph;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// A <see cref="ProjectGraphNode"/> as an <see cref="IPredictionGraphNode"/>. See <see cref="MSBuildPredictionExtensions.ToPredictionGraph"/>.
    /// </summary>
    public sealed class ProjectGraphPredictionNode : IPredictionGraphNode
    {
        private readonly List<IPredictionGraphNode> _projectReferences = new List<IPredictionGraphNode>();

        internal ProjectGraphPredictionNode(ProjectGraphNode projectGraphNode)
        {
            ProjectGraphNode = projectGraphNode;
            Project = new ProjectInstancePredictionProject(projectGraphNode.ProjectInstance);
        }

        /// <summary>Gets the graph node.</summary>
        public ProjectGraphNode ProjectGraphNode { get; }

        /// <inheritdoc/>
        public IPredictionProject Project { get; }

        /// <inheritdoc/>
        public IReadOnlyCollection<IPredictionGraphNode> ProjectReferences => _projectReferences;

        internal void AddProjectReference(IPredictionGraphNode node) => _projectReferences.Add(node);
    }
}