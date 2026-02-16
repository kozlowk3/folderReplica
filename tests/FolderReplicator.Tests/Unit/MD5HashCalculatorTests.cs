using NUnit.Framework;
using FluentAssertions;
using System;
using System.IO;
using FolderReplicator.Components.Infrastructure;
using System.Text;

namespace FolderReplicator.Tests.Unit
{
    [TestFixture]
    public class MD5HashCalculatorTests
    {
        private string? _tempPath;

        [TearDown]
        public void TearDown()
        {
                if (!string.IsNullOrEmpty(_tempPath) && File.Exists(_tempPath))
                    File.Delete(_tempPath);
        }

        [Test]
        public void CalculateHash_ReturnsExpectedMD5()
        {
            // Arrange
            _tempPath = Path.GetTempFileName();
            File.WriteAllBytes(_tempPath, Encoding.UTF8.GetBytes("My test content 123"));

            var calculator = new MD5HashCalculator();

            // Act
            var hash = calculator.CalculateHash(_tempPath);

            // Assert
            hash.Should().Be("04fb78b1e2c6ecf304416f23aa375d8d");
        }

        [Test]
        public void CalculateHash_ThrowsArgumentExceptionWhenNull()
        {
            // Arrange
            var calculator = new FolderReplicator.Components.Infrastructure.MD5HashCalculator();

            // Act
            Action act = () => calculator.CalculateHash(null!);

            // Assert
            act.Should().Throw<ArgumentException>().WithMessage("*filePath*");
        }

        [Test]
        public void CalculateHash_ThrowsFileNotFoundException()
        {
            // Arrange
            var nonExistent = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
            if (File.Exists(nonExistent)) File.Delete(nonExistent);
            var calculator = new FolderReplicator.Components.Infrastructure.MD5HashCalculator();

            // Act
            Action act = () => calculator.CalculateHash(nonExistent);

            // Assert
            act.Should().Throw<FileNotFoundException>().WithMessage("*not found*");
        }
    }
}
