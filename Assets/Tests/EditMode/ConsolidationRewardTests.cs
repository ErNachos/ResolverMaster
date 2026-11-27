using System;
using NUnit.Framework;
using ResolverMaster.Core.Ads;

namespace ResolverMaster.Tests
{
    public sealed class ConsolidationRewardTests
    {
        sealed class Network : IRewardedAdProvider
        {
            public bool IsReady { get; set; } = true;
            public bool IsLoading => false;
            public Action Earned, Closed, Failed;
            public void Load(Action<bool> done) { IsReady = true; done(true); }
            public void Show(Action earned, Action closed, Action failed)
            {
                IsReady = false; Earned = earned; Closed = closed; Failed = failed;
            }
        }

        [TestCase("earned")]
        [TestCase("closed")]
        [TestCase("failed")]
        public void CallbackFromPreviousAd_CannotAffectTheNextAd(string kind)
        {
            var net = new Network();
            var ads = new RewardedAdController(net, null);
            ads.Start();
            ads.Show(null, null);
            Action stale = kind == "earned" ? net.Earned : kind == "closed" ? net.Closed : net.Failed;
            net.Closed();
            ads.Tick(0.02f, true); ads.Tick(0.02f, true);
            int rewards = 0, refused = 0;
            ads.Show(() => rewards++, () => refused++);
            stale();
            ads.Tick(0.02f, true); ads.Tick(0.02f, true);
            Assert.IsTrue(ads.IsShowing, "a callback belongs only to the ad that registered it");
            net.Closed();
            ads.Tick(0.02f, true); ads.Tick(0.02f, true);
            Assert.AreEqual(0, rewards, "no valid earned callback for the second ad");
            Assert.AreEqual(1, refused);
        }
    }
}
