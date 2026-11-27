using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ResolverMaster.Core.Save;

namespace ResolverMaster.Tests
{
    public sealed class ConsolidationSaveTests
    {
        [Test]
        public void LockedDestination_PreservesLastSave_AndRetryIsIdempotent()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-io-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "fixture.json");
                var store = new SaveStore(path);
                var old = new SaveData(); old.settings.language = "en";
                Assert.IsTrue(store.Save(old));
                byte[] before = File.ReadAllBytes(path);
                var next = new SaveData(); next.settings.language = "it";
                using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    LogAssert.Expect(LogType.Error, new Regex("^SaveStore: save failed\\."));
                    Assert.IsFalse(store.Save(next));
                    CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
                }
                Assert.AreEqual("en", store.Load().settings.language);
                Assert.IsTrue(store.Save(next));
                Assert.IsTrue(store.Save(next));
                Assert.AreEqual("it", store.Load().settings.language);
                Assert.IsFalse(File.Exists(path + ".tmp"));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
