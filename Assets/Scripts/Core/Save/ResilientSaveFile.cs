using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ResolverMaster.Core.Save
{
    /// <summary>Durable temporary write, last-good backup and non-destructive recovery. JSON schema and filename stay unchanged.</summary>
    internal static class ResilientSaveFile
    {
        [Serializable] sealed class Header { public int version = 0; }
        public static int Version(string json) => JsonUtility.FromJson<Header>(json).version;

        public static bool TryReadVersion(string path, out int version)
        {
            version = 0;
            try
            {
                if (!File.Exists(path)) return false;
                string text = File.ReadAllText(path, Encoding.UTF8).Trim();
                if (!text.StartsWith("{") || !text.EndsWith("}")) return false;
                version = Version(text);
                return version > 0;
            }
            catch (Exception) { return false; }
        }

        public static bool TryRead(string path, out string json)
        {
            json = null;
            try
            {
                if (!File.Exists(path)) return false;
                var text = File.ReadAllText(path, Encoding.UTF8).Trim();
                if (!text.StartsWith("{") || !text.EndsWith("}") || Version(text) < 1) return false;
                var parsed = JsonUtility.FromJson<SaveData>(text);
                if (parsed == null) return false;
                json = text;
                return true;
            }
            catch (Exception) { return false; }
        }

        static void Flush(string path)
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) file.Flush(true);
        }

        public static void Write(string path, string json, int supportedVersion)
        {
            if (Version(json) > supportedVersion)
                throw new InvalidOperationException("A newer save version is read-only in this app.");
            string recoveredSource = null;
            foreach (string candidate in new[] { path, path + ".tmp", path + ".bak" })
            {
                // A future schema may no longer deserialize as today's model. Protect its header independently.
                if (TryReadVersion(candidate, out var candidateVersion) && candidateVersion > supportedVersion)
                    throw new InvalidOperationException("A newer save version is read-only in this app.");
                if (!TryRead(candidate, out var previous)) continue;
                if (Version(previous) > supportedVersion)
                    throw new InvalidOperationException("A newer save version is read-only in this app.");
                recoveredSource = candidate;
                break;
            }
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            // Preserve a recovered orphan before reusing the staging filename.
            if (recoveredSource == tmp) { File.Copy(tmp, path + ".bak", true); Flush(path + ".bak"); }
            byte[] bytes = new UTF8Encoding(false).GetBytes(json);
            using (var file = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (!File.Exists(path)) { File.Move(tmp, path); return; }
            bool validPrimary = TryRead(path, out _);
            if (!validPrimary)
            {
                try { File.Copy(path, path + ".corrupt", true); } catch (IOException) { }
            }
            try { File.Replace(tmp, path, validPrimary ? path + ".bak" : null); }
            catch (PlatformNotSupportedException) { CommitWithoutReplace(path, tmp, validPrimary); }
            catch (NotSupportedException) { CommitWithoutReplace(path, tmp, validPrimary); }
        }

        static void CommitWithoutReplace(string path, string tmp, bool validPrimary)
        {
            // Never copy over the live file. If interrupted after removal, .tmp or the flushed .bak is recoverable.
            if (validPrimary) { File.Copy(path, path + ".bak", true); Flush(path + ".bak"); }
            File.Delete(path);
            File.Move(tmp, path);
        }
    }
}
