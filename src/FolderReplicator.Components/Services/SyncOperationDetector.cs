using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using FolderReplicator.Components.Models;
using FolderReplicator.Components.Abstractions;

namespace FolderReplicator.Components.Services
{
    public class SyncOperationDetector
    {
        private readonly IHashCalculator _hashCalculator;

        public SyncOperationDetector(IHashCalculator hashCalculator)
        {
            _hashCalculator = hashCalculator ?? throw new ArgumentNullException(nameof(hashCalculator));
        }

        public IEnumerable<SyncOperation> DetectOperations(
            string sourceDir,
            string replicaDir,
            IEnumerable<string> sourceFiles,
            IEnumerable<string> replicaFiles)
        {
            throw new NotImplementedException();
        }
    }
}
