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
            _tempPath = Path.GetTempFileName();
            File.WriteAllText(_tempPath, "My test content 123");

            var calculator = new FolderReplicator.Components.Infrastructure.MD5HashCalculator();
            var hash = calculator.CalculateHash(_tempPath);

            hash.Should().Be("b10a8db164e0754105b7a99be72e3fe5");
        }

        [Test]
        public void CalculateHash_ThrowsArgumentExceptionWhenNull()
        {
            var calculator = new FolderReplicator.Components.Infrastructure.MD5HashCalculator();

            Action act = () => calculator.CalculateHash(null!);

            act.Should().Throw<ArgumentException>().WithMessage("*filePath*");
        }

        [Test]
        public void CalculateHash_ThrowsFileNotFoundException()
        {
            var nonExistent = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
            if (File.Exists(nonExistent)) File.Delete(nonExistent);

            var calculator = new FolderReplicator.Components.Infrastructure.MD5HashCalculator();

            Action act = () => calculator.CalculateHash(nonExistent);

            act.Should().Throw<FileNotFoundException>().WithMessage("*not found*");
        }
    }
}
