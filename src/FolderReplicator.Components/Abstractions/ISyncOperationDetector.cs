using System.Collections.Generic;
using FolderReplicator.Components.Models;

namespace FolderReplicator.Components.Abstractions
{
    public interface ISyncOperationDetector
    {
        IEnumerable<SyncOperation> DetectOperations(
            string sourceDir,
            string replicaDir,
            IEnumerable<string> sourceFiles,
            IEnumerable<string> replicaFiles);
    }
}
