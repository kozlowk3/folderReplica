# FolderReplicator

CLI tool for one-way folder synchronization with periodic execution and logging.

Run from the solution root:

```bash
dotnet run --project src/FolderReplicator.Console -- --source <path> --replica <path> --interval 60 --log ./sync.log
```

Arguments

- --source <path>
	- Required
	- Absolute or relative path to the source folder.
	- If the path does not exist, the app exits with an error.

- --replica <path>
	- Required
	- Absolute or relative path to the replica folder.
	- If the path does not exist, it is created automatically.

- --interval <seconds>
	- Optional
	- Time in seconds between synchronization cycles.
	- Defaults to 60 when not provided or when a non-positive value is given.

- --log <path>
	- Required
	- Path to the log file (relative or absolute).
	- Logs are also written to the console.

Project Structure

- src/ contains the application code
- tests/ contains unit and integration tests

Technologies

- .NET 9
- Serilog
- System.CommandLine
- Moq
- NUnit
- FluentAssertions