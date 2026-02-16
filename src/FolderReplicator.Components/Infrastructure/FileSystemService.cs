using System;
using System.Collections.Generic;
using System.IO;
using FolderReplicator.Components.Abstractions;

namespace FolderReplicator.Components.Infrastructure
{
    public class FileSystemService : IFileSystemService
    {
        public IEnumerable<string> GetFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.AllDirectories)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(path));

            if (!Directory.Exists(path))
                return Array.Empty<string>();

            return Directory.GetFiles(path, searchPattern, searchOption);
        }

        public void CopyFile(string source, string destination, bool overwrite = true)
        {
            if (string.IsNullOrWhiteSpace(source))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(source));
            if (string.IsNullOrWhiteSpace(destination))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(destination));

            File.Copy(source, destination, overwrite: overwrite);
        }

        public void DeleteFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(path));

            if (File.Exists(path))
                File.Delete(path);
        }

        public void CreateDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(path));

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }

        public bool DirectoryExists(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            return Directory.Exists(path);
        }
    }
}
