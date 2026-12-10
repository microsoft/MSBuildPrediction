// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.IO;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// The file system predictors read. Hosts can provide their own, e.g. to observe or virtualize file system access.
    /// </summary>
    public abstract class PredictionFileSystem
    {
        /// <summary>Gets a file system that reads the real one.</summary>
        public static PredictionFileSystem Default => DefaultFileSystem.Instance;

        /// <summary>Opens a text file.</summary>
        /// <param name="path">The file path.</param>
        /// <returns>A reader of the file.</returns>
        public abstract TextReader ReadFile(string path);

        /// <summary>Opens a file.</summary>
        /// <param name="path">The file path.</param>
        /// <param name="mode">The file mode.</param>
        /// <param name="access">The file access.</param>
        /// <param name="share">The file share.</param>
        /// <returns>The file stream.</returns>
        public abstract Stream GetFileStream(string path, FileMode mode, FileAccess access, FileShare share);

        /// <summary>Reads a text file.</summary>
        /// <param name="path">The file path.</param>
        /// <returns>The file's text.</returns>
        public abstract string ReadFileAllText(string path);

        /// <summary>Enumerates the files in a directory.</summary>
        /// <param name="path">The directory path.</param>
        /// <param name="searchPattern">The search pattern.</param>
        /// <param name="searchOption">Whether to search subdirectories.</param>
        /// <returns>The file paths.</returns>
        public abstract IEnumerable<string> EnumerateFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly);

        /// <summary>Enumerates the subdirectories of a directory.</summary>
        /// <param name="path">The directory path.</param>
        /// <param name="searchPattern">The search pattern.</param>
        /// <param name="searchOption">Whether to search subdirectories.</param>
        /// <returns>The directory paths.</returns>
        public abstract IEnumerable<string> EnumerateDirectories(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly);

        /// <summary>Gets whether a directory exists.</summary>
        /// <param name="path">The path.</param>
        /// <returns>Whether it exists.</returns>
        public abstract bool DirectoryExists(string path);

        /// <summary>Gets whether a file exists.</summary>
        /// <param name="path">The path.</param>
        /// <returns>Whether it exists.</returns>
        public abstract bool FileExists(string path);

        /// <summary>Gets whether a file or directory exists.</summary>
        /// <param name="path">The path.</param>
        /// <returns>Whether it exists.</returns>
        public virtual bool FileOrDirectoryExists(string path) => FileExists(path) || DirectoryExists(path);
    }
}