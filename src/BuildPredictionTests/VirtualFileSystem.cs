// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Build.FileSystem;

namespace Microsoft.Build.Prediction.Tests
{
    /// <summary>
    /// An in-memory file system. Files added to it don't exist on disk, so a predictor can only find them by going through the file system it was given.
    /// </summary>
    internal sealed class VirtualFileSystem : MSBuildFileSystemBase
    {
        private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<string> _directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets the paths passed to <see cref="FileOrDirectoryExists"/>, normalized.</summary>
        public List<string> FileOrDirectoryExistsChecks { get; } = new List<string>();

        public VirtualFileSystem AddFile(string path, string content = "")
        {
            path = Normalize(path);
            _files[path] = content;

            string directory = Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(directory) && _directories.Add(directory))
            {
                directory = Path.GetDirectoryName(directory);
            }

            return this;
        }

        public override bool FileExists(string path) => _files.ContainsKey(Normalize(path));

        public override bool DirectoryExists(string path) => _directories.Contains(Normalize(path));

        public override bool FileOrDirectoryExists(string path)
        {
            FileOrDirectoryExistsChecks.Add(Normalize(path));
            return FileExists(path) || DirectoryExists(path);
        }

        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Enumerate(_files.Keys, path, searchPattern, searchOption);

        public override IEnumerable<string> EnumerateDirectories(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => Enumerate(_directories, path, searchPattern, searchOption);

        public override IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.TopDirectoryOnly)
            => EnumerateDirectories(path, searchPattern, searchOption).Concat(EnumerateFiles(path, searchPattern, searchOption));

        public override string ReadFileAllText(string path) => _files.TryGetValue(Normalize(path), out string content) ? content : throw new FileNotFoundException(path);

        public override byte[] ReadFileAllBytes(string path) => Encoding.UTF8.GetBytes(ReadFileAllText(path));

        public override TextReader ReadFile(string path) => new StringReader(ReadFileAllText(path));

        public override Stream GetFileStream(string path, FileMode mode, FileAccess access, FileShare share)
            => mode == FileMode.Open && access == FileAccess.Read
                ? new MemoryStream(ReadFileAllBytes(path))
                : throw new NotSupportedException();

        public override FileAttributes GetAttributes(string path) => throw new NotSupportedException();

        public override DateTime GetLastWriteTimeUtc(string path) => throw new NotSupportedException();

        private static string Normalize(string path)
        {
            path = Path.GetFullPath(path);
            string root = Path.GetPathRoot(path);
            return path.Length > root.Length ? path.TrimEnd(Path.DirectorySeparatorChar) : path;
        }

        private IEnumerable<string> Enumerate(IEnumerable<string> entries, string path, string searchPattern, SearchOption searchOption)
        {
            string directory = Normalize(path);
            if (!_directories.Contains(directory))
            {
                throw new DirectoryNotFoundException(path);
            }

            var nameRegex = new Regex("^" + Regex.Escape(searchPattern).Replace(@"\*", ".*").Replace(@"\?", ".") + "$", RegexOptions.IgnoreCase);
            string prefix = directory + Path.DirectorySeparatorChar;
            return entries
                .Where(entry => entry.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && (searchOption == SearchOption.AllDirectories || Path.GetDirectoryName(entry).Equals(directory, StringComparison.OrdinalIgnoreCase))
                    && nameRegex.IsMatch(Path.GetFileName(entry)))
                .Select(entry => Path.Combine(path, entry.Substring(prefix.Length)))
                .ToList();
        }
    }
}