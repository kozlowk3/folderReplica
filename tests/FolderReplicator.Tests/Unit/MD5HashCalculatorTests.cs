using NUnit.Framework;
using FluentAssertions;
using System;
using System.IO;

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
        public void CalculateHash_GivenKnownContent_ReturnsExpectedMD5()
        {
            _tempPath = Path.GetTempFileName();
            File.WriteAllText(_tempPath, "Hello World");

            var calculator = new FolderReplicator.Components.Infrastructure.MD5HashCalculator();
            var hash = calculator.CalculateHash(_tempPath);

            hash.Should().Be("b10a8db164e0754105b7a99be72e3fe5");
        }
    }
}
