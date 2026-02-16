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
        var sourceOption = new Option<string>("--source") { Required = true };
        var replicaOption = new Option<string>("--replica") { Required = true };
        var intervalOption = new Option<int>("--interval");
        var logOption = new Option<string>("--log") { Required = true };

        var rootCommand = new RootCommand("One-way folder synchronization tool")
        {
            sourceOption,
            replicaOption,
            intervalOption,
            logOption
        };

        rootCommand.SetAction(async (parseResult, token) =>
        {
            var source = parseResult.GetRequiredValue(sourceOption);
            var replica = parseResult.GetRequiredValue(replicaOption);
            var interval = parseResult.GetValue(intervalOption);
            var logPath = parseResult.GetRequiredValue(logOption);

            if (interval <= 0)
                interval = 60;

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

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);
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
        });

        var parseResult = rootCommand.Parse(args);
        return await parseResult.InvokeAsync();
    }
}