using System;
using Microsoft.Extensions.Logging;
using FolderReplicator.Components.Abstractions;

namespace FolderReplicator.Components.Services
{
    public class FolderSynchronizer
    {
        private readonly IFileSystemService _fileSystemService;
        private readonly ISyncOperationDetector _detector;
        private readonly ILogger<FolderSynchronizer> _logger;

        public FolderSynchronizer(
            IFileSystemService fileSystemService,
            ISyncOperationDetector detector,
            ILogger<FolderSynchronizer> logger)
        {
            _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
            _detector = detector ?? throw new ArgumentNullException(nameof(detector));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Synchronize(string sourceDir, string replicaDir)
        {
            throw new NotImplementedException();
        }
    }
}
