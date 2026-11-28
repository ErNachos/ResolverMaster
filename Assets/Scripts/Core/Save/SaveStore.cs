using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ResolverMaster.Core.Save
{
    /// <summary>
    /// Reads and writes the save file at a given path. Safe write: the JSON goes to "&lt;file&gt;.tmp" first, then replaces the old file,
    /// so a crash mid-write never leaves a half-written save.
    /// </summary>
    public sealed class SaveStore
    {
        public const string FileName = "save.json";

        public string Path { get; }

        public SaveStore(string path) { Path = path; }

        /// <summary>The store used by the app: persistentDataPath/save.json.</summary>
        public static SaveStore Default() => new SaveStore(System.IO.Path.Combine(Application.persistentDataPath, FileName));

        public bool IsReadOnly { get; private set; }

        public SaveData Load()
        {
            IsReadOnly = false;
            foreach (string candidate in new[] { Path, Path + ".tmp", Path + ".bak" })
            {
                if (ResilientSaveFile.TryReadVersion(candidate, out var version) && version > SaveData.CurrentVersion) IsReadOnly = true;
                if (!ResilientSaveFile.TryRead(candidate, out var json)) continue;
                var data = SaveSerializer.FromJson(json);
                IsReadOnly |= data.version > SaveData.CurrentVersion;
                return data;
            }
            return new SaveData();
        }

        public bool Save(SaveData data)
        {
            try
            {
                if (IsReadOnly) throw new InvalidOperationException("A newer save version is read-only in this app.");
                ResilientSaveFile.Write(Path, SaveSerializer.ToJson(data), SaveData.CurrentVersion);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("SaveStore: save failed. " + e.Message);
                return false;
            }
        }
    }
}
