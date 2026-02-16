using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using FolderReplicator.Components.Abstractions;
using FolderReplicator.Components.Models;
using FolderReplicator.Components.Services;

namespace FolderReplicator.Tests.Unit;

[TestFixture]
public class SyncOperationDetectorTests
{
    private Mock<IHashCalculator> _hashMock = null!;
    private SyncOperationDetector _detector = null!;

    [SetUp]
    public void SetUp()
    {
        _hashMock = new Mock<IHashCalculator>(MockBehavior.Strict);
        _detector = new SyncOperationDetector(_hashMock.Object);
    }

    [Test]
    public void Ctor_ThrowsNullExceptionEhenCalucateHashIsNull()
    {
        FluentActions.Invoking(() => new SyncOperationDetector(null!))
            .Should().Throw<ArgumentNullException>()
            .WithParameterName("hashCalculator");
    }

    [Test]
    public void DetectOperations_ThrowsNullExceptionWhenSourceDirIsNull()
    {
        FluentActions.Invoking(() =>
                _detector.DetectOperations(null!, "replica", Array.Empty<string>(), Array.Empty<string>()).ToList())
            .Should().Throw<ArgumentNullException>()
            .WithParameterName("sourceDir");
    }

    [Test]
    public void DetectOperations_ThrowsNullExceptionWhenReplicaIsNull()
    {
        FluentActions.Invoking(() =>
                _detector.DetectOperations("source", null!, Array.Empty<string>(), Array.Empty<string>()).ToList())
            .Should().Throw<ArgumentNullException>()
            .WithParameterName("replicaDir");
    }

    [Test]
    public void DetectOperations_FileOnlyInSource()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "src");
        var replicaDir = Path.Combine("root", "replica");

        var rel = Path.Combine("sub", "a.txt");
        var sourceFile = Path.Combine(sourceDir, rel);

        // Act
        var results = _detector
            .DetectOperations(sourceDir, replicaDir, new[] { sourceFile }, Enumerable.Empty<string>())
            .ToList();

        // Assert
        results.Should().HaveCount(1);
        results[0].Type.Should().Be(OperationType.Create);
        results[0].RelativePath.Should().Be(rel);
        results[0].FullSourcePath.Should().Be(sourceFile);

        results[0].FullReplicaPath.Should().Be(Path.Combine(replicaDir, rel));
    }

    [Test]
    public void DetectOperations_FileOnlyInReplica()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "src");
        var replicaDir = Path.Combine("root", "replica");

        var relativePath = Path.Combine("sub", "a.txt");
        var replicaFile = Path.Combine(replicaDir, relativePath);

        // Act
        var results = _detector
            .DetectOperations(sourceDir, replicaDir, Enumerable.Empty<string>(), new[] { replicaFile })
            .ToList();

        // Assert
        results.Should().HaveCount(1);
        results[0].Type.Should().Be(OperationType.Delete);
        results[0].RelativePath.Should().Be(relativePath);
        results[0].FullSourcePath.Should().BeNull();
        results[0].FullReplicaPath.Should().Be(replicaFile);
    }

    [Test]
    public void DetectOperations_FileInBothWithDifferentHashes()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "src");
        var replicaDir = Path.Combine("root", "replica");

        var rel = Path.Combine("sub", "c.txt");
        var sourceFile = Path.Combine(sourceDir, rel);
        var replicaFile = Path.Combine(replicaDir, rel);

        _hashMock.Setup(h => h.CalculateHash(sourceFile)).Returns("AAA");
        _hashMock.Setup(h => h.CalculateHash(replicaFile)).Returns("BBB");

        // Act
        var results = _detector
            .DetectOperations(sourceDir, replicaDir, new[] { sourceFile }, new[] { replicaFile })
            .ToList();

        // Assert
        results.Should().HaveCount(1);
        results[0].Type.Should().Be(OperationType.Update);
        results[0].RelativePath.Should().Be(rel);
        results[0].FullSourcePath.Should().Be(sourceFile);
        results[0].FullReplicaPath.Should().Be(replicaFile);

        _hashMock.VerifyAll();
    }

    [Test]
    public void DetectOperations_FileInBothWithSameHashes()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "src");
        var replicaDir = Path.Combine("root", "replica");

        var rel = Path.Combine("sub", "d.txt");
        var sourceFile = Path.Combine(sourceDir, rel);
        var replicaFile = Path.Combine(replicaDir, rel);

        _hashMock.Setup(h => h.CalculateHash(sourceFile)).Returns("SAME");
        _hashMock.Setup(h => h.CalculateHash(replicaFile)).Returns("SAME");

        // Act
        var results = _detector
            .DetectOperations(sourceDir, replicaDir, new[] { sourceFile }, new[] { replicaFile })
            .ToList();

        // Assert
        results.Should().BeEmpty();
        _hashMock.VerifyAll();
    }

    [Test]
    public void DetectOperations_MixedFiles()
    {
        // Arrange
        var sourceDir = Path.Combine("root", "src");
        var replicaDir = Path.Combine("root", "replica");

        var relCreate = Path.Combine("newFileDir", "new.txt");
        var relUpdate = Path.Combine("changedFileDir", "changed.txt");
        var relDelete = Path.Combine("oldFileDir", "old.txt");

        var srcCreate = Path.Combine(sourceDir, relCreate);
        var srcUpdate = Path.Combine(sourceDir, relUpdate);

        var repUpdate = Path.Combine(replicaDir, relUpdate);
        var repDelete = Path.Combine(replicaDir, relDelete);

        _hashMock.Setup(h => h.CalculateHash(srcUpdate)).Returns("AAA");
        _hashMock.Setup(h => h.CalculateHash(repUpdate)).Returns("BBB");

        // Act
        var results = _detector
            .DetectOperations(
                sourceDir,
                replicaDir,
                new[] { srcCreate, srcUpdate },
                new[] { repUpdate, repDelete })
            .ToList();

        // Assert
        results.Should().HaveCount(3);

        results.Should().ContainSingle(op => op.Type == OperationType.Create && op.RelativePath == relCreate)
            .Which.FullReplicaPath.Should().Be(Path.Combine(replicaDir, relCreate));

        results.Should().ContainSingle(op => op.Type == OperationType.Update && op.RelativePath == relUpdate);

        results.Should().ContainSingle(op => op.Type == OperationType.Delete && op.RelativePath == relDelete);

        _hashMock.VerifyAll();
    }
}