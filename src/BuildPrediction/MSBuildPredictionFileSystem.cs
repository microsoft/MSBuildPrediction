// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.IO;
using Microsoft.Build.FileSystem;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// An MSBuild file system (e.g. the one an evaluation used) as a <see cref="PredictionFileSystem"/>.
    /// </summary>
    public sealed class MSBuildPredictionFileSystem : PredictionFileSystem
    {
        private readonly MSBuildFileSystemBase _fileSystem;

        /// <summary>Initializes a new instance of the <see cref="MSBuildPredictionFileSystem"/> class.</summary>
        /// <param name="fileSystem">The MSBuild file system.</param>
        public MSBuildPredictionFileSystem(MSBuildFileSystemBase fileSystem)
        {
            _fileSystem = fileSystem.ThrowIfNull(nameof(fileSystem));
        }

        /// <inheritdoc/>
        public override TextReader ReadFile(string path) => _fileSystem.ReadFile(path);

        /// <inheritdoc/>
        public override Stream GetFileStream(string path, FileMode mode, FileAccess access, FileShare share) => _fileSystem.GetFileStream(path, mode, access, share);

        /// <inheritdoc/>
        public override string ReadFileAllText(string path) => _fileSystem.ReadFileAllText(path);

        /// <inheritdoc/>
        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => _fileSystem.EnumerateFiles(path, searchPattern, searchOption);

        /// <inheritdoc/>
        public override IEnumerable<string> EnumerateDirectories(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => _fileSystem.EnumerateDirectories(path, searchPattern, searchOption);

        /// <inheritdoc/>
        public override bool DirectoryExists(string path) => _fileSystem.DirectoryExists(path);

        /// <inheritdoc/>
        public override bool FileExists(string path) => _fileSystem.FileExists(path);

        /// <inheritdoc/>
        public override bool FileOrDirectoryExists(string path) => _fileSystem.FileOrDirectoryExists(path);
    }
}