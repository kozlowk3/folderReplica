using FolderReplicator.Components.Abstractions;
using System;
using System.IO;
using System.Security.Cryptography;

namespace FolderReplicator.Components.Infrastructure
{
    public class MD5HashCalculator : IHashCalculator
    {
        public string CalculateHash(string filePath)
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(filePath);
            var hashBytes = md5.ComputeHash(stream);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
