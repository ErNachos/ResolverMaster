using System;
using System.Threading;
using NUnit.Framework;
using ResolverMaster.Core.Ads;

namespace ResolverMaster.Tests
{
    /// <summary>ErNa-017: the reward of a rewarded ad, with a fake network, in every order of its events.</summary>
    public sealed class ErNa017AdTests
    {
        sealed class FakeAd : IRewardedAdProvider
        {
            public bool IsReady { get; set; } = true;
            public bool IsLoading => false;
            public Action Earned, Closed, Failed;
            public void Load(Action<bool> done) { IsReady = true; done(true); }
            public void Show(Action earned, Action closed, Action failed)
            {
                IsReady = false;
                Earned = earned; Closed = closed; Failed = failed;
            }
        }

        sealed class Host : IAdHost
        {
            public int Starts, Ends, NotAvailable, NotCompleted;
            public void AdStarted() => Starts++;
            public void AdEnded() => Ends++;
            public void ShowNotAvailable() => NotAvailable++;
            public void ShowNotCompleted() => NotCompleted++;
        }

        static void Frames(RewardedAdController ads, int n = 3)
        {
            for (int i = 0; i < n; i++) ads.Tick(0.02f, true);
        }

        [TestCase("earned-then-closed", 1)]
        [TestCase("closed-then-earned", 1)]
        [TestCase("closed-no-reward", 0)]
        [TestCase("open-error", 0)]
        [TestCase("double-earned", 1)]
        [TestCase("other-thread", 1)]
        public void Reward_OnceAndOnlyIfEarned_InAnyOrder_ButtonsUsableAgain(string scenario, int expected)
        {
            var net = new FakeAd();
            var host = new Host();
            var ads = new RewardedAdController(net, host);
            ads.Start();
            int rewards = 0, refused = 0, mainThread = Thread.CurrentThread.ManagedThreadId, rewardThread = -1;
            ads.Show(() => { rewards++; rewardThread = Thread.CurrentThread.ManagedThreadId; }, () => refused++);
            Assert.IsTrue(ads.IsShowing);
            Assert.IsFalse(ads.IsAvailable, "no second ad while one is on screen");

            switch (scenario)
            {
                case "earned-then-closed": net.Earned(); net.Closed(); Frames(ads); break;
                case "closed-then-earned": net.Closed(); Frames(ads); net.Earned(); break;
                case "closed-no-reward": net.Closed(); Frames(ads); break;
                case "open-error": net.Failed(); Frames(ads); net.Earned(); break;
                case "double-earned": net.Earned(); net.Closed(); net.Earned(); Frames(ads); net.Earned(); net.Closed(); Frames(ads); break;
                case "other-thread":
                    var queue = new MainThreadQueue();
                    var worker = new Thread(() => { queue.Post(net.Earned); queue.Post(net.Closed); });
                    worker.Start();
                    Assert.IsTrue(worker.Join(2000));
                    Assert.AreEqual(0, rewards, "nothing runs on the SDK thread");
                    Assert.AreEqual(2, queue.Drain());
                    Frames(ads);
                    Assert.AreEqual(mainThread, rewardThread, "the reward runs on the main thread");
                    break;
            }

            Assert.AreEqual(expected, rewards, scenario);
            Assert.IsFalse(ads.IsShowing, "the game is never left waiting");
            Assert.IsTrue(ads.IsAvailable, "the buttons work again");
            Assert.AreEqual(1, host.Starts);
            Assert.AreEqual(1, host.Ends, "input and sound back exactly once");
            if (scenario == "open-error") Assert.AreEqual(1, host.NotAvailable, "an ad that does not open says so");
            if (scenario == "closed-no-reward") Assert.AreEqual(1, host.NotCompleted, "an early close says: no reward");
            if (expected == 0) Assert.AreEqual(1, refused, "no reward: the screen is refreshed once");
            if (scenario == "earned-then-closed" || scenario == "double-earned") Assert.AreEqual(0, refused);
        }

        [Test]
        public void SafetyNet_AnAdThatNeverCloses_EndsAfterMaxSeconds_LateEarnedStillPaysOnce()
        {
            var net = new FakeAd();
            var host = new Host();
            var ads = new RewardedAdController(net, host, watchdogSeconds: 8f, retrySeconds: 30f, maxShowSeconds: 60f);
            ads.Start();
            int rewards = 0;
            ads.Show(() => rewards++, null);
            ads.Tick(500f, true);   // one huge frame (e.g. a resume) counts at most 0.25 s
            Assert.IsTrue(ads.IsShowing);
            for (int i = 0; i < 590; i++) ads.Tick(0.1f, true);
            Assert.IsTrue(ads.IsShowing, "under the limit the ad may still be on screen");
            for (int i = 0; i < 20; i++) ads.Tick(0.1f, true);
            Assert.IsFalse(ads.IsShowing, "never waits forever");
            Assert.AreEqual(1, host.Ends);
            Assert.AreEqual(1, host.NotCompleted);
            net.Earned(); net.Earned(); net.Closed(); Frames(ads);
            Assert.AreEqual(1, rewards, "a late entitlement is paid once");
        }
    }

    /// <summary>ErNa-017: the Plumber Story grows to 18 chapters without changing the levels already played.</summary>
    public sealed class ErNa017PlumberTests
    {
        [Test]
        public void Story_162Levels_First117Unchanged_Level117Unlocks118()
        {
            var text = UnityEngine.Resources.Load<UnityEngine.TextAsset>(ResolverMaster.Games.Plumber.PlumberModule.StoryResourcesPath);
            Assert.IsNotNull(text);
            var set = UnityEngine.JsonUtility.FromJson<ResolverMaster.Games.Plumber.PlumberLevelSet>(text.text);
            Assert.AreEqual(162, set.levels.Count);
            Assert.AreEqual(ResolverMaster.Games.Plumber.PlumberLevelSet.FrozenFingerprint,
                ResolverMaster.Games.Plumber.PlumberLevelSet.Fingerprint(set.levels, ResolverMaster.Games.Plumber.PlumberLevelSet.FrozenLevels),
                "levels 1-117: same grids, order and minimum moves");
            for (int i = 0; i < set.levels.Count; i++)
            {
                Assert.AreEqual(i + 1, set.levels[i].number);
                Assert.AreEqual(i / 9 + 1, set.levels[i].chapter);
                Assert.LessOrEqual(set.levels[i].width, 7);
                Assert.LessOrEqual(set.levels[i].height, i < ResolverMaster.Games.Plumber.PlumberLevelSet.FrozenLevels ? 9 : 12, "ErNa-018: up to 7x12 from chapter 14");
            }

            var cfg = UnityEngine.ScriptableObject.CreateInstance<ResolverMaster.Games.Plumber.PlumberConfig>();
            var book = ResolverMaster.Games.Plumber.PlumberModule.BuildBook(set.levels, cfg.chapters);
            Assert.AreEqual(18, book.Chapters.Count);
            var progress = new ResolverMaster.Core.Save.ProgressBlock();
            for (int i = 0; i < 117; i++) progress.SetBest(ResolverMaster.Core.Puzzle.StoryProgress.Mode, book.IdOf(i), 1 + i % 3);
            Assert.IsTrue(ResolverMaster.Core.Puzzle.StoryProgress.IsLevelUnlocked(progress, book, 117), "a player who finished level 117 finds 118 open");
            Assert.IsFalse(ResolverMaster.Core.Puzzle.StoryProgress.IsLevelUnlocked(progress, book, 118));
            UnityEngine.Object.DestroyImmediate(cfg);
        }
    }
}
