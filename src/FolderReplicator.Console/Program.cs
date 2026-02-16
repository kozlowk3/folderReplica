using System.CommandLine;
using FolderReplicator.Components.Abstractions;
using FolderReplicator.Components.Infrastructure;
using FolderReplicator.Components.Services;
using Microsoft.Extensions.Logging;
using Serilog;

namespace FolderReplicator.ConsoleApp;

internal class Program
{
    static async Task<int> Main(string[] args)
    {
        var sourceOption = new Option<string>(
            name: "--source",
            description: "Path to the source folder to replicate from")
        { IsRequired = true };

        var replicaOption = new Option<string>(
            name: "--replica",
            description: "Path to the replica folder (will be synchronized)")
        { IsRequired = true };

        var intervalOption = new Option<int>(
            name: "--interval",
            description: "Synchronization interval in seconds (default: 60)",
            getDefaultValue: () => 60);

        var logOption = new Option<string>(
            name: "--log",
            description: "Path to the log file")
        { IsRequired = true };

        var rootCommand = new RootCommand("One-way folder synchronization tool")
        {
            sourceOption,
            replicaOption,
            intervalOption,
            logOption
        };

        rootCommand.SetHandler(async (source, replica, interval, logPath) =>
        {
            if (!Directory.Exists(source))
            {
                Console.Error.WriteLine($"Error: Source directory does not exist: {source}");
                Environment.Exit(1);
            }

            if (!Directory.Exists(replica))
            {
                Console.WriteLine($"Replica directory does not exist. Creating: {replica}");
                Directory.CreateDirectory(replica);
            }

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
                .CreateLogger();

            try
            {
                Log.Information("Starting folder replication: {Source} -> {Replica}", source, replica);
                Log.Information("Synchronization interval: {Interval} seconds", interval);

                using var loggerFactory = LoggerFactory.Create(builder => 
                    builder.AddSerilog(Log.Logger, dispose: true));

                IHashCalculator hashCalculator = new MD5HashCalculator();
                IFileSystemService fileSystemService = new FileSystemService();
                var detector = new SyncOperationDetector(hashCalculator);
                var synchronizer = new FolderSynchronizer(
                    fileSystemService, 
                    detector, 
                    loggerFactory.CreateLogger<FolderSynchronizer>());

                using var cts = new CancellationTokenSource();
                Console.CancelKeyPress += (_, e) =>
                {
                    Log.Information("Shutdown signal received. Stopping synchronization...");
                    e.Cancel = true;
                    cts.Cancel();
                };

                while (!cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        synchronizer.Synchronize(source, replica);
                        await Task.Delay(TimeSpan.FromSeconds(interval), cts.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Synchronization cycle failed. Retrying in {Interval} seconds...", interval);
                        await Task.Delay(TimeSpan.FromSeconds(interval), cts.Token);
                    }
                }

                Log.Information("Synchronization stopped gracefully.");
            }
            finally
            {
                await Log.CloseAndFlushAsync();
            }
        }, sourceOption, replicaOption, intervalOption, logOption);

        return await rootCommand.InvokeAsync(args);
    }
}