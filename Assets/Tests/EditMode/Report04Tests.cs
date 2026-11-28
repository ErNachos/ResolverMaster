using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ResolverMaster.Core.Save;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Ads;
namespace ResolverMaster.Tests
{
    public sealed class Report04Tests
    {
        string _dir, _path;
        SaveStore _store;
        bool Write(string lang) { var data = new SaveData(); data.settings.language = lang; return _store.Save(data); }
        string Read() => _store.Load().settings.language;

        [SetUp] public void Setup() { _dir = Path.Combine(Path.GetTempPath(), "report04-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_dir); _path = Path.Combine(_dir, "save.json"); _store = new SaveStore(_path); }
        [TearDown] public void Cleanup() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }
        string Json(string lang, int version = SaveData.CurrentVersion) { return "{\"version\":" + version + ",\"settings\":{\"language\":\"" + lang + "\"}}"; }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Save_RecoversCrashStates_WithoutReplacingAValidPrimary(int scenario)
        {
            if (scenario == 0) { File.WriteAllText(_path, "{broken"); File.WriteAllText(_path + ".bak", Json("en")); }
            if (scenario == 1) File.WriteAllText(_path + ".tmp", Json("en"));
            if (scenario == 2) { File.WriteAllText(_path, "{broken"); File.WriteAllText(_path + ".tmp", "{truncated"); File.WriteAllText(_path + ".bak", Json("en")); }
            if (scenario == 3) { File.WriteAllText(_path, Json("en")); File.WriteAllText(_path + ".tmp", Json("it")); }
            Assert.AreEqual("en", Read());
            if (scenario == 1)
            {
                Assert.IsTrue(Write("it"));
                Assert.IsTrue(File.Exists(_path + ".bak"));
                File.WriteAllText(_path, "{interrupted");
                Assert.AreEqual("en", Read());
            }
        }
        [Test]
        public void Save_FutureVersionIsNeverOverwritten()
        {
            File.WriteAllText(_path, Json("en", 99)); byte[] before = File.ReadAllBytes(_path);
            Assert.AreEqual("en", Read());
            LogAssert.Expect(LogType.Error, new Regex("^SaveStore: save failed"));
            Assert.IsFalse(Write("it")); CollectionAssert.AreEqual(before, File.ReadAllBytes(_path));
            // A future version can also change a known field's type. The file must remain byte-for-byte intact.
            string future = "{\"version\":99,\"settings\":{\"language\":[]},\"games\":[]}";
            File.WriteAllText(_path, future); before = File.ReadAllBytes(_path);
            Read();
            LogAssert.Expect(LogType.Error, new Regex("^SaveStore: save failed"));
            Assert.IsFalse(Write("it")); CollectionAssert.AreEqual(before, File.ReadAllBytes(_path));
        }
        [Test]
        public void Save_KeepsLastGoodBackup_AndLoadsLegacyVersion()
        {
            Assert.IsTrue(Write("en")); Assert.IsTrue(Write("it"));
            Assert.IsTrue(File.Exists(_path + ".bak"));
            File.WriteAllText(_path, "{broken"); Assert.AreEqual("en", Read());
            File.WriteAllText(_path, Json("en", 1)); Assert.AreEqual("en", Read());
            Assert.IsTrue(Write("it")); Assert.AreEqual("it", Read());
        }
        [Test] public void PrivacyPolicy_AlwaysAvailableInBothAppLanguages()
        {
            var loc = LocalizationLoader.Load(Language.Italian);
            Assert.AreEqual("Informativa sulla privacy", loc.Get(PrivacyPolicy.Key));
            StringAssert.EndsWith("/privacy-it", PrivacyPolicy.Url(loc.Current));
            loc.SetLanguage(Language.English);
            Assert.AreEqual("Privacy policy", loc.Get(PrivacyPolicy.Key));
            StringAssert.EndsWith("/privacy-en", PrivacyPolicy.Url(loc.Current));

        }
        sealed class Provider : IRewardedAdProvider
        {
            public bool IsReady => true;
            public bool IsLoading => false;
            public int Shows, Loads;
            public void Load(Action<bool> done) { Loads++; done(true); }
            public void Show(Action earned, Action closed, Action failed) { Shows++; earned(); closed(); }
        }
        [Test]
        public void ConsentWithdrawal_BlocksShowsAndRetries_AndCanResume()
        {
            var provider = new Provider();
            var ads = new RewardedAdController(provider, null);
            int reward = 0, closed = 0;
            ads.Start(); ads.Stop(); ads.Tick(100f, true);
            ads.Show(() => reward++, () => closed++);
            Assert.AreEqual(0, provider.Shows); Assert.AreEqual(0, provider.Loads);
            Assert.AreEqual(0, reward); Assert.AreEqual(1, closed);
            ads.Start(); ads.Show(() => reward++, () => closed++);
            ads.Tick(0.1f, true); ads.Tick(0.1f, true);
            Assert.AreEqual(1, reward); Assert.AreEqual(1, provider.Shows);
        }

    }
}
