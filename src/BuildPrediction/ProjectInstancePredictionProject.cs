// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Build.Exceptions;
using Microsoft.Build.Execution;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// A <see cref="ProjectInstance"/> as an <see cref="IPredictionProject"/>.
    /// </summary>
    public sealed class ProjectInstancePredictionProject : IPredictionProject
    {
        private readonly ConcurrentDictionary<string, IReadOnlyCollection<IPredictionItem>> _itemsByType = new ConcurrentDictionary<string, IReadOnlyCollection<IPredictionItem>>(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyDictionary<string, IPredictionTarget> _targets;

        /// <summary>Initializes a new instance of the <see cref="ProjectInstancePredictionProject"/> class.</summary>
        /// <param name="projectInstance">The evaluated project.</param>
        public ProjectInstancePredictionProject(ProjectInstance projectInstance)
        {
            ProjectInstance = projectInstance.ThrowIfNull(nameof(projectInstance));
        }

        /// <summary>Gets the evaluated project.</summary>
        public ProjectInstance ProjectInstance { get; }

        /// <inheritdoc/>
        public string FullPath => ProjectInstance.FullPath;

        /// <inheritdoc/>
        public string Directory => ProjectInstance.Directory;

        /// <inheritdoc/>
        /// <remarks>
        /// Counted by item type: for a project instance over an immutable project (<see cref="ProjectInstance.FromImmutableProjectSource"/>),
        /// <see cref="ProjectInstance.Items"/> creates every item instance to count them.
        /// </remarks>
        public int ItemCount => ProjectInstance.ItemTypes.Sum(itemType => ProjectInstance.GetItems(itemType).Count);

        /// <inheritdoc/>
        public IReadOnlyDictionary<string, IPredictionTarget> Targets
            => LazyInitializer.EnsureInitialized(
                ref _targets,
                () => ProjectInstance.Targets.ToDictionary(
                    target => target.Key,
                    target => (IPredictionTarget)new ProjectTargetInstancePredictionTarget(target.Value),
                    StringComparer.OrdinalIgnoreCase));

        /// <inheritdoc/>
        public IReadOnlyList<string> DefaultTargets => ProjectInstance.DefaultTargets;

        /// <inheritdoc/>
        public IReadOnlyList<string> InitialTargets => ProjectInstance.InitialTargets;

        /// <inheritdoc/>
        public IReadOnlyList<string> ImportPaths => ProjectInstance.ImportPaths;

        /// <inheritdoc/>
        public string GetPropertyValue(string name) => ProjectInstance.GetPropertyValue(name);

        /// <inheritdoc/>
        public IReadOnlyCollection<IPredictionItem> GetItems(string itemType)
            => _itemsByType.GetOrAdd(
                itemType,
                type => ProjectInstance.GetItems(type).Select(item => (IPredictionItem)new ProjectItemInstancePredictionItem(this, item)).ToArray());

        /// <inheritdoc/>
        public string ExpandString(string unexpandedValue)
        {
            try
            {
                return ProjectInstance.ExpandString(unexpandedValue);
            }
            catch (InvalidProjectFileException ex)
            {
                throw new PredictionEvaluationException(ex.Message, ex);
            }
        }

        /// <inheritdoc/>
        public bool EvaluateCondition(string condition)
        {
            try
            {
                return ProjectInstance.EvaluateCondition(condition);
            }
            catch (InvalidProjectFileException ex)
            {
                throw new PredictionEvaluationException(ex.Message, ex);
            }
        }
    }
}