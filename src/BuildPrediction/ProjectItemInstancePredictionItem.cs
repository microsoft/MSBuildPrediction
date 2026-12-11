// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Build.Execution;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// A <see cref="ProjectItemInstance"/> as an <see cref="IPredictionItem"/>.
    /// </summary>
    public sealed class ProjectItemInstancePredictionItem : IPredictionItem
    {
        internal ProjectItemInstancePredictionItem(IPredictionProject project, ProjectItemInstance item)
        {
            Project = project;
            ProjectItemInstance = item;
        }

        /// <summary>Gets the evaluated item.</summary>
        public ProjectItemInstance ProjectItemInstance { get; }

        /// <inheritdoc/>
        public IPredictionProject Project { get; }

        /// <inheritdoc/>
        public string ItemType => ProjectItemInstance.ItemType;

        /// <inheritdoc/>
        public string EvaluatedInclude => ProjectItemInstance.EvaluatedInclude;

        /// <inheritdoc/>
        public string GetMetadataValue(string name) => ProjectItemInstance.GetMetadataValue(name);
    }
}