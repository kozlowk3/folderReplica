using NUnit.Framework;
using FluentAssertions;
using System;
using System.IO;
using FolderReplicator.Components.Infrastructure;

namespace FolderReplicator.Tests.Unit
{
    [TestFixture]
    public class FileSystemServiceTests
    {
        private string? _testDir;

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_testDir) && Directory.Exists(_testDir))
                    Directory.Delete(_testDir, recursive: true);
        }

        [Test]
        public void CreateDirectory_And_DirectoryExists_WorksOnDisk()
        {
            // Arrange
            var svc = new FileSystemService();
            _testDir = Path.Combine(Path.GetTempPath(), "directory_test_" + Guid.NewGuid().ToString("N"));
            svc.DirectoryExists(_testDir).Should().BeFalse();

            // Act
            svc.CreateDirectory(_testDir);

            // Assert
            svc.DirectoryExists(_testDir).Should().BeTrue();
        }
    }
}
