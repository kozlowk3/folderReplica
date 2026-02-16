namespace FolderReplicator.Components.Models
{
    public record SyncOperation(
        string RelativePath,
        OperationType Type,
        string? FullSourcePath = null,
        string? FullReplicaPath = null
    );
}
