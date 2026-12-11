// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// An evaluated MSBuild project, as predictors see it. Implementations wrap an evaluation: MSBuild's
    /// (see Microsoft.Build.Prediction's ProjectInstance adapter) or any other evaluator's.
    /// </summary>
    /// <remarks>
    /// Implementations must be safe to read from multiple threads, since predictors run in parallel.
    /// </remarks>
    public interface IPredictionProject
    {
        /// <summary>Gets the full path of the project file.</summary>
        string FullPath { get; }

        /// <summary>Gets the directory of the project file.</summary>
        string Directory { get; }

        /// <summary>Gets the total number of evaluated items, which is used to schedule larger projects first.</summary>
        int ItemCount { get; }

        /// <summary>Gets the targets, by name (case-insensitive).</summary>
        IReadOnlyDictionary<string, IPredictionTarget> Targets { get; }

        /// <summary>Gets the evaluated default targets.</summary>
        IReadOnlyList<string> DefaultTargets { get; }

        /// <summary>Gets the evaluated initial targets.</summary>
        IReadOnlyList<string> InitialTargets { get; }

        /// <summary>Gets the full paths of the files the project imported, excluding the project itself.</summary>
        IReadOnlyList<string> ImportPaths { get; }

        /// <summary>Gets the unescaped value of a property, or the empty string if it isn't defined.</summary>
        /// <param name="name">The property name.</param>
        /// <returns>The value.</returns>
        string GetPropertyValue(string name);

        /// <summary>Gets the items of an item type, in evaluation order.</summary>
        /// <param name="itemType">The item type.</param>
        /// <returns>The items; empty if there are none.</returns>
        IReadOnlyCollection<IPredictionItem> GetItems(string itemType);

        /// <summary>Expands properties, item lists and escapes in a string, with the project's evaluated state.</summary>
        /// <param name="unexpandedValue">The string to expand.</param>
        /// <returns>The unescaped expansion.</returns>
        /// <exception cref="PredictionEvaluationException">The string can't be expanded.</exception>
        string ExpandString(string unexpandedValue);

        /// <summary>
        /// Evaluates a condition with the project's evaluated state. Predictors should use
        /// <c>MsBuildHelpers.EvaluateConditionCarefully</c>, which reports the condition's Exists() checks to the
        /// prediction file system.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <returns>The condition's value.</returns>
        /// <exception cref="PredictionEvaluationException">The condition can't be evaluated.</exception>
        bool EvaluateCondition(string condition);
    }
}