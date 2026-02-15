using System;
using System.IO;
using FolderReplicator.Components.Abstractions;
using System.Security.Cryptography;

namespace FolderReplicator.Components.Infrastructure
{
    public class MD5HashCalculator : IHashCalculator
    {
        public string CalculateHash(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException("File not found.", filePath);

            using var md5 = MD5.Create();
            using var stream = File.OpenRead(filePath);
            var hashBytes = md5.ComputeHash(stream);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
