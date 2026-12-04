// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Build.FileSystem;

#pragma warning disable RS0030 // Banned APIs. This is the one place which is allowed to access the file system directly.

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// The file system predictors use when the caller doesn't provide one. It is backed directly by <see cref="System.IO"/>.
    /// </summary>
    internal sealed class DefaultFileSystem : MSBuildFileSystemBase
    {
        public static readonly DefaultFileSystem Instance = new DefaultFileSystem();

        private DefaultFileSystem()
        {
        }

        /// <inheritdoc/>
        public override TextReader ReadFile(string path) => new StreamReader(path);

        /// <inheritdoc/>
        public override Stream GetFileStream(string path, FileMode mode, FileAccess access, FileShare share) => new FileStream(path, mode, access, share);

        /// <inheritdoc/>
        public override string ReadFileAllText(string path) => File.ReadAllText(path);

        /// <inheritdoc/>
        public override byte[] ReadFileAllBytes(string path) => File.ReadAllBytes(path);

        /// <inheritdoc/>
        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Directory.EnumerateFiles(path, searchPattern, searchOption);

        /// <inheritdoc/>
        public override IEnumerable<string> EnumerateDirectories(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Directory.EnumerateDirectories(path, searchPattern, searchOption);

        /// <inheritdoc/>
        public override IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Directory.EnumerateFileSystemEntries(path, searchPattern, searchOption);

        /// <inheritdoc/>
        public override FileAttributes GetAttributes(string path) => File.GetAttributes(path);

        /// <inheritdoc/>
        public override DateTime GetLastWriteTimeUtc(string path) => File.GetLastWriteTimeUtc(path);

        /// <inheritdoc/>
        public override bool DirectoryExists(string path) => Directory.Exists(path);

        /// <inheritdoc/>
        public override bool FileExists(string path) => File.Exists(path);

        /// <inheritdoc/>
        public override bool FileOrDirectoryExists(string path) => File.Exists(path) || Directory.Exists(path);
    }
}