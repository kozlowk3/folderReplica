using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using FolderReplicator.Components.Models;
using FolderReplicator.Components.Abstractions;

namespace FolderReplicator.Components.Services
{
    public class SyncOperationDetector : ISyncOperationDetector
    {
        private readonly IHashCalculator _hashCalculator;

        public SyncOperationDetector(IHashCalculator hashCalculator)
        {
            _hashCalculator = hashCalculator ?? throw new ArgumentNullException(nameof(hashCalculator));
        }

        public virtual IEnumerable<SyncOperation> DetectOperations(
            string sourceDir,
            string replicaDir,
            IEnumerable<string> sourceFiles,
            IEnumerable<string> replicaFiles)
        {
            ValidateInputs(sourceDir, replicaDir);

            var sourceMap = CreateFileMap(sourceDir, sourceFiles);
            var replicaMap = CreateFileMap(replicaDir, replicaFiles);

            var allRelativePaths = sourceMap.Keys.Union(replicaMap.Keys, StringComparer.OrdinalIgnoreCase)
                                                 .OrderBy(k => k, StringComparer.OrdinalIgnoreCase);

            foreach (var relPath in allRelativePaths)
            {
                var op = DetermineOperation(relPath, sourceMap, replicaMap, replicaDir);
                if (op is not null)
                    yield return op;
            }
        }

        private void ValidateInputs(string sourceDir, string replicaDir)
        {
            if (string.IsNullOrWhiteSpace(sourceDir)) throw new ArgumentNullException(nameof(sourceDir));
            if (string.IsNullOrWhiteSpace(replicaDir)) throw new ArgumentNullException(nameof(replicaDir));
        }

        private Dictionary<string, string> CreateFileMap(string baseDir, IEnumerable<string> files)
        {
            return (files ?? Enumerable.Empty<string>())
                .Select(f => new { Full = f, Rel = Normalize(Path.GetRelativePath(baseDir, f)) })
                .Where(x => !string.IsNullOrEmpty(x.Rel) && x.Rel != ".")
                .ToDictionary(x => x.Rel, x => x.Full, StringComparer.OrdinalIgnoreCase);
        }

        private SyncOperation? DetermineOperation(
            string relPath,
            Dictionary<string, string> sourceMap,
            Dictionary<string, string> replicaMap,
            string replicaDir)
        {
            var inSource = sourceMap.TryGetValue(relPath, out var sourceFull);
            var inReplica = replicaMap.TryGetValue(relPath, out var replicaFull);

            if (inSource && !inReplica)
            {
                return new SyncOperation(relPath, OperationType.Create, sourceFull, Path.Combine(replicaDir, relPath));
            }

            if (!inSource && inReplica)
            {
                return new SyncOperation(relPath, OperationType.Delete, FullReplicaPath: replicaFull);
            }

            if (inSource && inReplica)
            {
                if (AreFilesDifferent(sourceFull!, replicaFull!))
                {
                    return new SyncOperation(relPath, OperationType.Update, sourceFull, replicaFull);
                }
            }

            return null;
        }

        private bool AreFilesDifferent(string sourcePath, string replicaPath)
        {
            var sourceHash = _hashCalculator.CalculateHash(sourcePath);
            var replicaHash = _hashCalculator.CalculateHash(replicaPath);
            return !string.Equals(sourceHash, replicaHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string path)
        {
            return path?.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar) ?? string.Empty;
        }
    }
}