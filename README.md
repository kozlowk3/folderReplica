# folderReplica

C# solution for folder synchronization. The application is intended to be run using `dotnet run` (from a terminal or VS Code), not as a standalone `.exe`.

Quick start:

- From the solution root, run:

```powershell
dotnet run --project src/FolderReplicator.Console/FolderReplicator.Console.csproj -- C:\pathA C:\pathB --dry-run
```

