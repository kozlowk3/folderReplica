using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using FolderReplicator.Components.Abstractions;
using FolderReplicator.Components.Models;

namespace FolderReplicator.Components.Services
{
    public class FolderSynchronizer
    {
        private readonly IFileSystemService _fileSystemService;
        private readonly SyncOperationDetector _detector;
        private readonly ILogger<FolderSynchronizer> _logger;

        public FolderSynchronizer(
            IFileSystemService fileSystemService,
            SyncOperationDetector detector,
            ILogger<FolderSynchronizer> logger)
        {
            _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
            _detector = detector ?? throw new ArgumentNullException(nameof(detector));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Synchronize(string sourceDir, string replicaDir)
        {
            if (string.IsNullOrWhiteSpace(sourceDir))
                throw new ArgumentException("Source directory cannot be null or empty.", nameof(sourceDir));
            if (string.IsNullOrWhiteSpace(replicaDir))
                throw new ArgumentException("Replica directory cannot be null or empty.", nameof(replicaDir));

            var sourceFiles = _fileSystemService.GetFiles(sourceDir, "*", SearchOption.AllDirectories);
            var replicaFiles = _fileSystemService.GetFiles(replicaDir, "*", SearchOption.AllDirectories);

            var operations = _detector.DetectOperations(sourceDir, replicaDir, sourceFiles, replicaFiles);

            int successCount = 0;
            int errorCount = 0;

            foreach (var operation in operations)
            {
                try
                {
                    ExecuteOperation(operation);
                    successCount++;
                }
                catch (Exception ex)
                {
                    errorCount++;
                    _logger.LogError(ex, "Failed to execute {OperationType} for {Path}",
                        operation.Type, operation.RelativePath);
                }
            }

            _logger.LogInformation("Synchronization completed: {Success} succeeded, {Errors} failed",
                successCount, errorCount);
        }

        private void ExecuteOperation(SyncOperation operation)
        {
            switch (operation.Type)
            {
                case OperationType.Create:
                case OperationType.Update:
                    _fileSystemService.CopyFile(operation.FullSourcePath!, operation.FullReplicaPath!, true);
                    _logger.LogInformation("{Action}: {Path}", operation.Type, operation.RelativePath);
                    break;

                case OperationType.Delete:
                    _fileSystemService.DeleteFile(operation.FullReplicaPath!);
                    _logger.LogInformation("Deleted: {Path}", operation.RelativePath);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown operation type: {operation.Type}");
            }
        }
    }
}
