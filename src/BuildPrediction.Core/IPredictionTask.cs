// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace Microsoft.Build.Prediction
{
    /// <summary>A task in an <see cref="IPredictionTarget"/>, unevaluated.</summary>
    public interface IPredictionTask
    {
        /// <summary>Gets the task name.</summary>
        string Name { get; }

        /// <summary>Gets the full path of the file that defines the task's target.</summary>
        string FullPath { get; }

        /// <summary>Gets the unevaluated condition, or the empty string.</summary>
        string Condition { get; }

        /// <summary>
        /// Gets the unevaluated task parameters by name (case-insensitive), excluding Condition, ContinueOnError,
        /// MSBuildRuntime and MSBuildArchitecture.
        /// </summary>
        IReadOnlyDictionary<string, string> Parameters { get; }
    }
}