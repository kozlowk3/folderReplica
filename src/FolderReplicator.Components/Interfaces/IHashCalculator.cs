namespace FolderReplicator.Components.Abstractions
{
    public interface IHashCalculator
    {
        string CalculateHash(string filePath);
    }
}
