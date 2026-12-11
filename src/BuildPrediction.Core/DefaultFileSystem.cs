// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.IO;

#pragma warning disable RS0030 // Banned APIs. This is the one place which is allowed to access the file system directly.

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// The real file system.
    /// </summary>
    internal sealed class DefaultFileSystem : PredictionFileSystem
    {
        public static readonly DefaultFileSystem Instance = new DefaultFileSystem();

        private DefaultFileSystem()
        {
        }

        public override TextReader ReadFile(string path) => new StreamReader(path);

        public override Stream GetFileStream(string path, FileMode mode, FileAccess access, FileShare share) => new FileStream(path, mode, access, share);

        public override string ReadFileAllText(string path) => File.ReadAllText(path);

        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Directory.EnumerateFiles(path, searchPattern, searchOption);

        public override IEnumerable<string> EnumerateDirectories(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Directory.EnumerateDirectories(path, searchPattern, searchOption);

        public override bool DirectoryExists(string path) => Directory.Exists(path);

        public override bool FileExists(string path) => File.Exists(path);

        public override bool FileOrDirectoryExists(string path) => File.Exists(path) || Directory.Exists(path);
    }
}