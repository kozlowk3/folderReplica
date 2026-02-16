using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using FolderReplicator.Components.Abstractions;
using FolderReplicator.Components.Models;
using FolderReplicator.Components.Services;
using Microsoft.Extensions.Logging;

namespace FolderReplicator.Tests.Unit;

[TestFixture]
public class FolderSynchronizerTests
{
    private Mock<IFileSystemService> _fileSystemServiceMock = null!;
    private Mock<SyncOperationDetector> _detectorMock = null!;
    private ILogger<FolderSynchronizer> _logger = null!;
    private FolderSynchronizer _synchronizer = null!;

    [SetUp]
    public void SetUp()
    {
        _fileSystemServiceMock = new Mock<IFileSystemService>(MockBehavior.Strict);
        
        // SyncOperationDetector nie jest interfejsem, więc mockujemy go jako klasę
        var hashCalcMock = new Mock<IHashCalculator>();
        _detectorMock = new Mock<SyncOperationDetector>(hashCalcMock.Object) { CallBase = false };
        _detectorMock.Setup(d => d.DetectOperations(
            It.IsAny<string>(), 
            It.IsAny<string>(), 
            It.IsAny<IEnumerable<string>>(), 
            It.IsAny<IEnumerable<string>>()))
            .Returns(new List<SyncOperation>());

        // Logger nie musi być strict - to tylko side effect
        _logger = Mock.Of<ILogger<FolderSynchronizer>>();

        _synchronizer = new FolderSynchronizer(_fileSystemServiceMock.Object, _detectorMock.Object, _logger);
    }

    [Test]
    public void Ctor_WhenFileSystemServiceIsNull_Throws()
    {
        FluentActions.Invoking(() => new FolderSynchronizer(null!, _detectorMock.Object, _logger))
            .Should().Throw<ArgumentNullException>()
            .WithParameterName("fileSystemService");
    }

    [Test]
    public void Ctor_WhenDetectorIsNull_Throws()
    {
        FluentActions.Invoking(() => new FolderSynchronizer(_fileSystemServiceMock.Object, null!, _logger))
            .Should().Throw<ArgumentNullException>()
            .WithParameterName("detector");
    }

    [Test]
    public void Synchronize_WhenCreateOperation_CallsCopyFile()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "source");
        var replicaDir = Path.Combine("root", "replica");
        var relativePath = Path.Combine("sub", "file.txt");
        var sourceFile = Path.Combine(sourceDir, relativePath);
        var replicaFile = Path.Combine(replicaDir, relativePath);

        var createOp = new SyncOperation(relativePath, OperationType.Create, sourceFile, replicaFile);

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            .Returns(new[] { sourceFile });

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(replicaDir, "*", SearchOption.AllDirectories))
            .Returns(Array.Empty<string>());

        _detectorMock
            .Setup(d => d.DetectOperations(sourceDir, replicaDir, new[] { sourceFile }, Array.Empty<string>()))
            .Returns(new[] { createOp });

        _fileSystemServiceMock
            .Setup(f => f.CopyFile(sourceFile, replicaFile, true));

        // Act
        _synchronizer.Synchronize(sourceDir, replicaDir);

        // Assert
        _fileSystemServiceMock.Verify(f => f.CopyFile(sourceFile, replicaFile, true), Times.Once);
    }

    [Test]
    public void Synchronize_WhenDeleteOperation_CallsDeleteFile()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "source");
        var replicaDir = Path.Combine("root", "replica");
        var relativePath = Path.Combine("sub", "file.txt");
        var replicaFile = Path.Combine(replicaDir, relativePath);

        var deleteOp = new SyncOperation(relativePath, OperationType.Delete, FullReplicaPath: replicaFile);

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            .Returns(Array.Empty<string>());

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(replicaDir, "*", SearchOption.AllDirectories))
            .Returns(new[] { replicaFile });

        _detectorMock
            .Setup(d => d.DetectOperations(sourceDir, replicaDir, Array.Empty<string>(), new[] { replicaFile }))
            .Returns(new[] { deleteOp });

        _fileSystemServiceMock
            .Setup(f => f.DeleteFile(replicaFile));

        // Act
        _synchronizer.Synchronize(sourceDir, replicaDir);

        // Assert
        _fileSystemServiceMock.Verify(f => f.DeleteFile(replicaFile), Times.Once);
    }

    [Test]
    public void Synchronize_WhenUpdateOperation_CallsCopyFile()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "source");
        var replicaDir = Path.Combine("root", "replica");
        var relativePath = Path.Combine("sub", "file.txt");
        var sourceFile = Path.Combine(sourceDir, relativePath);
        var replicaFile = Path.Combine(replicaDir, relativePath);

        var updateOp = new SyncOperation(relativePath, OperationType.Update, sourceFile, replicaFile);

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            .Returns(new[] { sourceFile });

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(replicaDir, "*", SearchOption.AllDirectories))
            .Returns(new[] { replicaFile });

        _detectorMock
            .Setup(d => d.DetectOperations(sourceDir, replicaDir, new[] { sourceFile }, new[] { replicaFile }))
            .Returns(new[] { updateOp });

        _fileSystemServiceMock
            .Setup(f => f.CopyFile(sourceFile, replicaFile, true));

        // Act
        _synchronizer.Synchronize(sourceDir, replicaDir);

        // Assert
        _fileSystemServiceMock.Verify(f => f.CopyFile(sourceFile, replicaFile, true), Times.Once);
    }

    [Test]
    public void Synchronize_WhenMultipleOperations_ExecutesAll()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "source");
        var replicaDir = Path.Combine("root", "replica");

        var rel1 = Path.Combine("sub", "file1.txt");
        var rel2 = Path.Combine("sub", "file2.txt");
        var rel3 = Path.Combine("sub", "file3.txt");

        var sourceFile1 = Path.Combine(sourceDir, rel1);
        var sourceFile2 = Path.Combine(sourceDir, rel2);
        
        var replicaFile1 = Path.Combine(replicaDir, rel1);
        var replicaFile2 = Path.Combine(replicaDir, rel2);
        var replicaFile3 = Path.Combine(replicaDir, rel3);

        var createOp = new SyncOperation(rel1, OperationType.Create, sourceFile1, replicaFile1);
        var updateOp = new SyncOperation(rel2, OperationType.Update, sourceFile2, replicaFile2);
        var deleteOp = new SyncOperation(rel3, OperationType.Delete, FullReplicaPath: replicaFile3);

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            .Returns(new[] { sourceFile1, sourceFile2 });

        _fileSystemServiceMock
            .Setup(f => f.GetFiles(replicaDir, "*", SearchOption.AllDirectories))
            .Returns(new[] { replicaFile2, replicaFile3 });

        _detectorMock
            .Setup(d => d.DetectOperations(
                sourceDir, 
                replicaDir, 
                new[] { sourceFile1, sourceFile2 }, 
                new[] { replicaFile2, replicaFile3 }))
            .Returns(new[] { createOp, updateOp, deleteOp });

        _fileSystemServiceMock
            .Setup(f => f.CopyFile(sourceFile1, replicaFile1, true));

        _fileSystemServiceMock
            .Setup(f => f.CopyFile(sourceFile2, replicaFile2, true));

        _fileSystemServiceMock
            .Setup(f => f.DeleteFile(replicaFile3));

        // Act
        _synchronizer.Synchronize(sourceDir, replicaDir);

        // Assert
        _fileSystemServiceMock.Verify(f => f.CopyFile(sourceFile1, replicaFile1, true), Times.Once);
        _fileSystemServiceMock.Verify(f => f.CopyFile(sourceFile2, replicaFile2, true), Times.Once);
        _fileSystemServiceMock.Verify(f => f.DeleteFile(replicaFile3), Times.Once);
    }
}