using System;
using System.Collections.Generic;
using System.IO;

namespace FolderReplicator.Components.Abstractions
{
    public interface IFileSystemService
    {
        IEnumerable<string> GetFiles(string path, string searchPattern = "*", SearchOption searchOption = SearchOption.AllDirectories);
        void CopyFile(string source, string destination, bool overwrite = true);
        void DeleteFile(string path);
        void CreateDirectory(string path);
        bool DirectoryExists(string path);
    }
}
