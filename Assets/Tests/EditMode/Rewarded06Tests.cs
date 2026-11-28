using System;
using NUnit.Framework;
using ResolverMaster.Core.Ads;

namespace ResolverMaster.Tests
{
    public sealed class Rewarded06Tests
    {
        sealed class Network : IRewardedAdProvider
        {
            public bool IsReady => true;
            public bool IsLoading => false;
            public Action Earned, Closed, Failed;
            public void Load(Action<bool> done) => done(true);
            public void Show(Action earned, Action closed, Action failed)
            { Earned = earned; Closed = closed; Failed = failed; }
        }

        sealed class Host : IAdHost
        {
            public int Starts, Ends;
            public void AdStarted() => Starts++;
            public void AdEnded() => Ends++;
            public void ShowNotAvailable() { }
        }

        static RewardedAdController Ready(Network net, Host host)
        {
            var ads = new RewardedAdController(net, host);
            ads.Start();
            return ads;
        }

        [Test]
        public void FocusRetainedDuringLongNativeAd_DoesNotExpireRewardSession()
        {
            var net = new Network(); var host = new Host(); var ads = Ready(net, host);
            int rewards = 0;
            ads.Show(() => rewards++, null);
            for (int i = 0; i < 600; i++) ads.Tick(0.1f, true);
            Assert.IsTrue(ads.IsShowing, "focus alone does not prove native content closed");
            net.Earned(); net.Closed(); ads.Tick(0.02f, true); ads.Tick(0.02f, true);
            Assert.AreEqual(1, rewards);
            Assert.AreEqual(1, host.Ends);
        }

        [TestCase(false)] [TestCase(true)]
        public void LateEarned_BelongsToOriginalReceipt_ExactlyOnce(bool startNext)
        {
            var net = new Network(); var host = new Host(); var ads = Ready(net, host);
            int first = 0, second = 0;
            ads.Show(() => first++, null);
            var earned = net.Earned;
            net.Closed();
            for (int i = 0; i < 30; i++) ads.Tick(0.1f, true);
            Assert.AreEqual(0, first, "close alone never pays");
            if (startNext) ads.Show(() => second++, null);
            earned(); earned();
            Assert.AreEqual(1, first, "native entitlement survives UI completion");
            Assert.AreEqual(0, second);
            if (startNext)
            {
                Assert.IsTrue(ads.IsShowing);
                net.Closed(); ads.Tick(0.02f, true); ads.Tick(0.02f, true);
                Assert.AreEqual(0, second);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void FailureNeverPays_RegardlessOfEarnedOrder(bool earnedFirst)
        {
            var net = new Network(); var host = new Host(); var ads = Ready(net, host);
            int rewards = 0, refused = 0;
            ads.Show(() => rewards++, () => refused++);
            if (earnedFirst) net.Earned();
            net.Failed(); ads.Tick(0.02f, true); ads.Tick(0.02f, true);
            net.Earned(); net.Closed(); net.Failed();
            Assert.AreEqual(0, rewards); Assert.AreEqual(1, refused);
            Assert.AreEqual(1, host.Starts); Assert.AreEqual(1, host.Ends);
        }

        [Test]
        public void ReturnWatchdog_IgnoresSuspendedDelta_RestoresHost_StillAcceptsEntitlement()
        {
            var net = new Network(); var host = new Host(); var ads = Ready(net, host);
            int rewards = 0;
            ads.Show(() => rewards++, null);
            ads.ObserveAppPresence(false); // no rendered frame while the native Activity covers Unity
            ads.Tick(60f, true);
            Assert.IsTrue(ads.IsShowing, "resume frame is not sixty seconds of active frames");
            for (int i = 0; i < 100; i++) ads.Tick(0.1f, true);
            Assert.IsFalse(ads.IsShowing); Assert.AreEqual(1, host.Ends);
            Assert.AreEqual(0, rewards);
            net.Earned(); net.Earned();
            Assert.AreEqual(1, rewards);
        }

        [Test]
        public void NativeWorkerCallbacks_AreQueuedAndDeliveredOnUnityThread_AfterClose()
        {
            var net = new Network(); var host = new Host(); var ads = Ready(net, host);
            var go = new UnityEngine.GameObject("Rewarded06Queue");
            try
            {
                var runtime = go.AddComponent<AdMobRuntime>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(AdMobRuntime).GetField("_controller", flags).SetValue(runtime, ads);
                var post = typeof(AdMobRuntime).GetMethod("Post", flags);
                var update = typeof(AdMobRuntime).GetMethod("Update", flags);
                int main = System.Threading.Thread.CurrentThread.ManagedThreadId, delivered = -1, rewards = 0;
                ads.Show(() => { delivered = System.Threading.Thread.CurrentThread.ManagedThreadId; rewards++; }, null);
                var worker = new System.Threading.Thread(() => post.Invoke(runtime, new object[] { net.Closed }));
                worker.Start(); Assert.IsTrue(worker.Join(2000));
                update.Invoke(runtime, null); update.Invoke(runtime, null);
                Assert.IsFalse(ads.IsShowing); Assert.AreEqual(0, rewards);
                worker = new System.Threading.Thread(() => post.Invoke(runtime, new object[] { net.Earned }));
                worker.Start(); Assert.IsTrue(worker.Join(2000));
                Assert.AreEqual(0, rewards, "no Unity/game callback on the native worker");
                update.Invoke(runtime, null);
                Assert.AreEqual(1, rewards); Assert.AreEqual(main, delivered);
                Assert.AreEqual(1, host.Ends);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [TestCase(false)] [TestCase(true)]
        public void RealOverlay_RestoresInputAndPreviousAudioState(bool alreadyPaused)
        {
            bool audio = UnityEngine.AudioListener.pause;
            var go = new UnityEngine.GameObject("Rewarded06Overlay");
            try
            {
                var overlay = go.AddComponent<ResolverMaster.Core.UI.AdOverlay>();
                var shield = new UnityEngine.GameObject("Shield"); shield.transform.SetParent(go.transform);
                shield.SetActive(false);
                typeof(ResolverMaster.Core.UI.AdOverlay).GetField("_shield", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(overlay, shield);
                UnityEngine.AudioListener.pause = alreadyPaused;
                var net = new Network(); var ads = new RewardedAdController(net, overlay); ads.Start();
                ads.Show(null, null);
                Assert.IsTrue(overlay.Blocking); Assert.IsTrue(UnityEngine.AudioListener.pause);
                net.Earned(); net.Closed(); ads.Tick(0.02f, true); ads.Tick(0.02f, true);
                Assert.IsFalse(overlay.Blocking);
                Assert.AreEqual(alreadyPaused, UnityEngine.AudioListener.pause);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.AudioListener.pause = audio; }
        }

        [Test]
        public void ConsentStop_BlocksNewShowsButPreservesAlreadyEarnedReward()
        {
            var net = new Network(); var host = new Host(); var ads = Ready(net, host);
            int rewards = 0;
            ads.Show(() => rewards++, null); ads.Stop();
            net.Earned(); net.Closed(); ads.Tick(0.02f, true); ads.Tick(0.02f, true);
            Assert.AreEqual(1, rewards); Assert.IsFalse(ads.Started);
            ads.Show(() => rewards++, null);
            Assert.AreEqual(1, rewards); Assert.AreEqual(1, host.Starts);
        }
    }
}
