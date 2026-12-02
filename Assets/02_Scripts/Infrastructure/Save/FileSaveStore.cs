using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DefenceAI.Application;
using DefenceAI.Domain;

namespace DefenceAI.Infrastructure
{
    public sealed class FileSaveStore : ISaveStore
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
        private readonly string _rootPath;
        private readonly JsonSaveCodec _codec;

        public FileSaveStore(string rootPath, JsonSaveCodec codec)
        {
            if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Save root is required.");
            _rootPath = Path.GetFullPath(rootPath);
            _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        }

        public string GetSavePath(string accountId)
        {
            if (string.IsNullOrWhiteSpace(accountId)) throw new ArgumentException("Account ID is required.");
            using (var hash = SHA256.Create())
            {
                string folder = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(accountId)))
                    .Replace("-", "").ToLowerInvariant();
                return Path.Combine(_rootPath, folder, "userdata.json");
            }
        }

        public async Task<SaveLoadResult> LoadAsync(string accountId)
        {
            string path = GetSavePath(accountId);
            var gate = Gates.GetOrAdd(path, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync().ConfigureAwait(false);
            try { return await Task.Run(() => LoadCore(path, accountId)).ConfigureAwait(false); }
            finally { gate.Release(); }
        }

        public async Task<long> SaveAsync(SaveDocument document, long expectedRevision)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (expectedRevision < 0 || expectedRevision == long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(expectedRevision));
            // Detach before scheduling I/O so callers cannot change an in-flight snapshot.
            document.Revision = expectedRevision + 1;
            string json = _codec.Encode(document);
            string accountId = document.AccountId;
            string path = GetSavePath(accountId);
            var gate = Gates.GetOrAdd(path, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync().ConfigureAwait(false);
            try
            {
                return await Task.Run(() =>
                {
                    var current = LoadCore(path, accountId);
                    if ((current.Document?.Revision ?? 0) != expectedRevision) throw new SaveConflictException();
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    string temporary = path + ".tmp";
                    byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                    using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush(true);
                    }
                    if (File.Exists(path))
                    {
                        // A corrupt primary must never replace the last known good backup.
                        File.Replace(temporary, path, current.RecoveredFromBackup ? path + ".corrupt" : path + ".bak");
                    }
                    else File.Move(temporary, path);
                    return expectedRevision + 1;
                }).ConfigureAwait(false);
            }
            finally { gate.Release(); }
        }

        private SaveLoadResult LoadCore(string path, string accountId)
        {
            bool primaryExists = File.Exists(path);
            bool backupExists = File.Exists(path + ".bak");
            if (!primaryExists && !backupExists) return new SaveLoadResult(null, false);
            if (primaryExists)
            {
                try { return new SaveLoadResult(_codec.Decode(File.ReadAllText(path), accountId), false); }
                catch (InvalidDataException) when (backupExists) { }
            }
            // Permission/I/O errors and incompatible versions/accounts are deliberately not treated as corruption.
            if (backupExists) return new SaveLoadResult(_codec.Decode(File.ReadAllText(path + ".bak"), accountId), true);
            throw new InvalidDataException("No valid save or backup. Existing data has been preserved.");
        }
    }
}
