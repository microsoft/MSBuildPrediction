// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace Microsoft.Build.Prediction
{
    /// <summary>A target of an <see cref="IPredictionProject"/>: its effective (last) definition, unevaluated.</summary>
    public interface IPredictionTarget
    {
        /// <summary>Gets the target name.</summary>
        string Name { get; }

        /// <summary>Gets the full path of the file that defines the target.</summary>
        string FullPath { get; }

        /// <summary>Gets the unevaluated condition, or the empty string.</summary>
        string Condition { get; }

        /// <summary>Gets the unevaluated DependsOnTargets, or the empty string.</summary>
        string DependsOnTargets { get; }

        /// <summary>Gets the unevaluated BeforeTargets, or the empty string.</summary>
        string BeforeTargets { get; }

        /// <summary>Gets the unevaluated AfterTargets, or the empty string.</summary>
        string AfterTargets { get; }

        /// <summary>Gets the target's tasks, in order. Property and item groups and OnError elements aren't tasks.</summary>
        IReadOnlyList<IPredictionTask> Tasks { get; }
    }
}