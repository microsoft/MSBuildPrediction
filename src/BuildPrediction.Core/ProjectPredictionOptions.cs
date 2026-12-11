// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// Represents various options used during project prediction to change behavior.
    /// </summary>
    public sealed class ProjectPredictionOptions
    {
        /// <summary>
        /// Gets or sets the max degree of parallelism to use for prediction execution. Defaults to <see cref="Environment.ProcessorCount"/>.
        /// </summary>
        /// <remarks>
        /// If the caller of <see cref="ProjectPredictionExecutor"/> is parallelizing across projects, it's recommended to set this to 1 to avoid over-scheduling.
        /// </remarks>
        public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;

        /// <summary>
        /// Gets or sets the file system predictors use for all file system access, such as existence checks, directory enumeration, and file reads.
        /// Defaults to <see langword="null"/>, which uses the physical file system.
        /// </summary>
        /// <remarks>
        /// Predictors may call the file system concurrently, so the implementation must be thread-safe.
        /// Hosts can pass a file system that wraps the one used for evaluation (with MSBuild, an <c>MSBuildFileSystemBase</c>
        /// through <c>MSBuildPredictionFileSystem</c>) to observe or virtualize every file system access made while predicting.
        /// Built-in predictors cache some file system results across projects, but never share them between file system instances.
        /// </remarks>
        public PredictionFileSystem FileSystem { get; set; }
    }
}