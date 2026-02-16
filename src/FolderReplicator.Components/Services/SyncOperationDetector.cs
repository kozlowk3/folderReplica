using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using FolderReplicator.Components.Models;
using FolderReplicator.Components.Abstractions;
namespace FolderReplicator.Components.Services;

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
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase);

        foreach (var relativePath in allRelativePaths)
        {
            var operation = DetermineOperation(relativePath, sourceMap, replicaMap, sourceDir, replicaDir);
            if (operation is not null)
                yield return operation;
        }
    }

    private void ValidateInputs(string sourceDir, string replicaDir)
    {
        if (sourceDir is null)
            throw new ArgumentNullException(nameof(sourceDir));
        if (replicaDir is null)
            throw new ArgumentNullException(nameof(replicaDir));
    }

    private Dictionary<string, string> CreateFileMap(string rootDir, IEnumerable<string> files)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var fullPath in files)
        {
            var relative = Normalize(Path.GetRelativePath(rootDir, fullPath));
            map[relative] = fullPath;
        }

        return map;
    }

    private SyncOperation? DetermineOperation(
        string relativePath,
        Dictionary<string, string> sourceMap,
        Dictionary<string, string> replicaMap,
        string sourceDir,
        string replicaDir)
    {
        var inSource = sourceMap.TryGetValue(relativePath, out var sourcePath);
        var inReplica = replicaMap.TryGetValue(relativePath, out var replicaPath);

        if (inSource && !inReplica)
            return new SyncOperation(relativePath, OperationType.Create, sourcePath!, Path.Combine(replicaDir, relativePath));

        if (!inSource && inReplica)
            return new SyncOperation(relativePath, OperationType.Delete, null, replicaPath!);

        if (inSource && inReplica)
        {
            if (AreFilesDifferent(sourcePath!, replicaPath!))
                return new SyncOperation(relativePath, OperationType.Update, sourcePath!, replicaPath!);
        }

        return null;
    }

    private bool AreFilesDifferent(string sourceFile, string replicaFile)
    {
        var sourceHash = _hashCalculator.CalculateHash(sourceFile);
        var replicaHash = _hashCalculator.CalculateHash(replicaFile);
        return !string.Equals(sourceHash, replicaHash, StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string path) => path.Replace(Path.DirectorySeparatorChar, '/');
}