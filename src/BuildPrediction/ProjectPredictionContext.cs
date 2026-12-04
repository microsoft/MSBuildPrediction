// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Build.Execution;
using Microsoft.Build.FileSystem;
using Microsoft.Build.Graph;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// The context for a single predictor's predictions for a single project during one prediction execution.
    /// It is used to report predictions and to access the file system.
    /// </summary>
    /// <remarks>
    /// This struct is used internally by the prediction library and is not intended to be created externally.
    /// <see cref="IProjectPredictor"/> and <see cref="IProjectGraphPredictor"/> instances receive this in their
    /// <see cref="IProjectPredictor.PredictInputsAndOutputs(ProjectInstance, ProjectPredictionContext)"/> and
    /// <see cref="IProjectGraphPredictor.PredictInputsAndOutputs(ProjectGraphNode, ProjectPredictionContext)"/> methods
    /// as a means to report predictions to the <see cref="IProjectPredictionCollector"/> and to access the file system through <see cref="FileSystem"/>.
    /// Generally the reporting methods on this struct should mirror those on <see cref="IProjectPredictionCollector"/>.
    /// </remarks>
#pragma warning disable CA1815 // Override equals and operator equals on value types. Justification: This struct is never compared or equated.
    public ref struct ProjectPredictionContext
#pragma warning restore CA1815 // Override equals and operator equals on value types
    {
        private readonly IProjectPredictionCollector _predictionCollector;

        private readonly ProjectInstance _projectInstance;

        private readonly string _predictorName;

        private readonly MSBuildFileSystemBase _fileSystem;

        /// <summary>Initializes a new instance of the <see cref="ProjectPredictionContext"/> struct.</summary>
        /// <remarks>
        /// Internal to avoid public creation.
        /// </remarks>
        internal ProjectPredictionContext(
            IProjectPredictionCollector predictionCollector,
            ProjectInstance projectInstance,
            string predictorName,
            MSBuildFileSystemBase fileSystem = null)
        {
            _predictionCollector = predictionCollector;
            _projectInstance = projectInstance;
            _predictorName = predictorName;
            _fileSystem = fileSystem ?? DefaultFileSystem.Instance;
        }

        /// <summary>
        /// Gets the file system predictors should use for all file system access, such as existence checks, directory enumeration, and file reads.
        /// </summary>
        /// <remarks>
        /// This is <see cref="ProjectPredictionOptions.FileSystem"/> when provided, or the physical file system otherwise.
        /// Using it rather than <c>System.IO.File</c> or <c>System.IO.Directory</c> lets hosts observe or virtualize predictor file system access.
        /// </remarks>
        public MSBuildFileSystemBase FileSystem => _fileSystem;

        /// <summary>
        /// Report a prediction for an input file.
        /// </summary>
        /// <param name="path">The path of the file input.</param>
        public void ReportInputFile(string path) => _predictionCollector.AddInputFile(path, _projectInstance, _predictorName);

        /// <summary>
        /// Report a prediction for an input directory. Implicitly this means the directory's contents, but not its subdirectories, are used as inputs. This is equivalent to a "*" glob.
        /// </summary>
        /// <param name="path">The path of the file input.</param>
        public void ReportInputDirectory(string path) => _predictionCollector.AddInputDirectory(path, _projectInstance, _predictorName);

        /// <summary>
        /// Report a prediction for an output file.
        /// </summary>
        /// <param name="path">The path of the directory output.</param>
        public void ReportOutputFile(string path) => _predictionCollector.AddOutputFile(path, _projectInstance, _predictorName);

        /// <summary>
        /// Report a prediction for an output directory.
        /// </summary>
        /// <param name="path">The path of the directory output.</param>
        public void ReportOutputDirectory(string path) => _predictionCollector.AddOutputDirectory(path, _projectInstance, _predictorName);
    }
}