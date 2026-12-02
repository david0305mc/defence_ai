using System;
using System.IO;
using DefenceAI.Application;
using DefenceAI.Domain;
using UnityEngine;

namespace DefenceAI.Infrastructure
{
    public sealed class JsonSaveCodec
    {
        private readonly GameCatalog _catalog;
        public JsonSaveCodec(GameCatalog catalog) => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

        public string Encode(SaveDocument document)
        {
            Validate(document, document?.AccountId);
            return JsonUtility.ToJson(document, true);
        }

        public SaveDocument Decode(string json, string accountId)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Empty save file.");
            SaveDocument document;
            try { document = JsonUtility.FromJson<SaveDocument>(json); }
            catch (ArgumentException exception) { throw new InvalidDataException("Invalid save JSON.", exception); }
            if (document == null) throw new InvalidDataException("Missing save document.");
            if (document.SaveVersion > SaveDocument.CurrentVersion)
                throw new SaveCompatibilityException("Save was written by a newer application. Do not overwrite it.");
            if (document.SaveVersion == 1) MigrateVersionOne(document);
            Validate(document, accountId);
            return document;
        }

        private static void MigrateVersionOne(SaveDocument document)
        {
            // v1 used the same records, but did not persist the next UID counter.
            if (document.User?.Buildings == null) throw new InvalidDataException("Incomplete v1 save.");
            long maxUid = 0;
            foreach (var row in document.User.Buildings)
            {
                if (row == null) throw new InvalidDataException("Null v1 building.");
                maxUid = Math.Max(maxUid, row.Uid);
            }
            if (maxUid == long.MaxValue) throw new InvalidDataException("UID sequence exhausted.");
            document.User.NextPersistentUid = Math.Max(document.User.NextPersistentUid, maxUid + 1);
            document.SaveVersion = SaveDocument.CurrentVersion;
        }

        private void Validate(SaveDocument document, string accountId)
        {
            if (document == null || document.SaveVersion != SaveDocument.CurrentVersion ||
                document.Revision <= 0 || document.LastSavedAtUnixMs < 0 || string.IsNullOrWhiteSpace(document.AccountId))
                throw new InvalidDataException("Invalid save metadata.");
            if (!string.Equals(document.AccountId, accountId, StringComparison.Ordinal))
                throw new SaveCompatibilityException("Save belongs to another account.");
            if (!string.Equals(document.ConfigVersion, _catalog.Version, StringComparison.Ordinal))
                throw new SaveCompatibilityException("Config version changed. An explicit content migration is required.");
            try { UserData.FromDto(_catalog, document.User); }
            catch (Exception exception) when (exception is ArgumentException || exception is OverflowException)
            { throw new InvalidDataException("Invalid saved game state.", exception); }
        }
    }
}
