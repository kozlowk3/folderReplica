using System.Collections.Generic;

namespace FolderReplicator.Components.Abstractions
{
    public interface IFileSystemService
    {
        IEnumerable<string> GetFiles(string path);
        void CopyFile(string source, string destination);
        void DeleteFile(string path);
        void CreateDirectory(string path);
        bool DirectoryExists(string path);
    }
}
