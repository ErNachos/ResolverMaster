using System;
using System.Collections.Generic;
using NUnit.Framework;
using ResolverMaster.Core.Ads;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.Save;
using ResolverMaster.Core.UI;
using ResolverMaster.Core.UI.Screens;
using ResolverMaster.Core.UI.Themes;
using ResolverMaster.Editor;
using ResolverMaster.Editor.Validation;
using UnityEditor;
using UnityEngine;

namespace ResolverMaster.Tests
{
    /// <summary>ErNa-020: the confirmation popup before every rewarded ad.</summary>
    public sealed class ErNa020Tests
    {
        /// <summary>An ad service that counts the shows and pays at once (like the test ad closed after the wait).</summary>
        sealed class FakeAds : IRewardedAdService
        {
            public bool Ready = true, Showing, Pay = true;
            public int Shows;
            public bool IsAvailable => !Showing;
            public bool IsShowing => Showing;
            public bool CanShowNow => Ready && !Showing;

            public void Show(Action onRewarded, Action onFailedOrClosed)
            {
                Shows++;
                (Pay ? onRewarded : onFailedOrClosed)?.Invoke();
            }
        }

        sealed class FakePopup : IAdConfirmPresenter
        {
            public int Presented;
            public RewardedAdUse Use;
            public Action Confirm;
            public Action<AdConfirmCancel> Cancel;
            public bool Showing { get; private set; }

            public void Present(RewardedAdUse use, Action confirm, Action<AdConfirmCancel> cancel)
            {
                Presented++;
                Use = use;
                Showing = true;
                Confirm = () => { Showing = false; confirm(); };
                Cancel = r => { Showing = false; cancel(r); };
            }
        }

        sealed class Network : IRewardedAdProvider
        {
            public bool IsReady { get; set; }
            public bool IsLoading => false;
            public int Shows;
            public void Load(Action<bool> done) { }
            public void Show(Action earned, Action closed, Action failed) => Shows++;
        }

        sealed class Host : IAdHost
        {
            public int NotAvailable;
            public void AdStarted() { }
            public void AdEnded() { }
            public void ShowNotAvailable() => NotAvailable++;
        }

        [Test]
        public void EveryUse_ShowsThePopupBeforeTheAd_WithItsTextsInItalianAndEnglish()
        {
            var ads = new FakeAds();
            var popup = new FakePopup();
            var log = new List<string>();
            var gate = new RewardedAdGate(() => ads, popup) { Diagnostic = log.Add };
            var loc = LocalizationLoader.Load(Language.Italian);
            foreach (var use in RewardedAdUses.All)
            {
                int rewards = 0;
                Assert.IsTrue(gate.Request(use, () => rewards++, null), use.ToString());
                Assert.IsTrue(popup.Showing && popup.Use == use, $"{use}: the popup first");
                Assert.AreEqual(0, ads.Shows, $"{use}: no ad before the answer");
                Assert.AreEqual(0, rewards);
                popup.Cancel(AdConfirmCancel.Button);
                foreach (var lang in LanguageCodes.All)
                foreach (var key in new[] { RewardedAdUses.TitleKey(use), RewardedAdUses.TextKey(use), LocKeys.AdConfirmWatch, LocKeys.AdConfirmCancel })
                    Assert.IsTrue(loc.Has(lang, key), $"'{key}' missing in {LanguageCodes.ToCode(lang)}");
            }
            CollectionAssert.Contains(log, "confirm-shown use=hint");
            CollectionAssert.Contains(log, "confirm-cancelled use=daily-continue reason=button");
            Assert.AreEqual(0, ads.Shows);
            // the validator rule: a direct Show on the ad service is found, the gate's Request and other Show calls are not
            Assert.IsTrue(RewardedGateCheck.DirectShow.IsMatch("_ctx.Ads.Show(() => { }, Refresh);"));
            Assert.IsTrue(RewardedGateCheck.DirectShow.IsMatch("ads?.Show(null, null);"));
            Assert.IsFalse(RewardedGateCheck.DirectShow.IsMatch("_ctx.RewardedGate.Request(RewardedAdUse.Hint, a, b);"));
            Assert.IsFalse(RewardedGateCheck.DirectShow.IsMatch("_pause.Show(GoHome, null); ctx.AdOverlay.ShowNotAvailable();"));
        }

        [Test]
        public void CancelBackAndTapOutside_StartNoAd_ConsumeNothing()
        {
            var run = ChallengeRunState.Start("plumber", 7);
            run.SetLevel(new ChallengeLevel { number = 1, seed = 3, data = "x", minMoves = 4, maxMoves = 9 });
            run.OnFailed();
            Assert.IsTrue(run.CanContinue);
            foreach (AdConfirmCancel reason in Enum.GetValues(typeof(AdConfirmCancel)))
            {
                var ads = new FakeAds();
                var popup = new FakePopup();
                var gate = new RewardedAdGate(() => ads, popup);
                int rewards = 0, closed = 0, cancelled = 0;
                gate.Request(RewardedAdUse.Continue, () => { rewards++; run.Continue(); }, () => closed++, () => cancelled++);
                popup.Cancel(reason);
                Assert.AreEqual(0, ads.Shows, $"{reason}: no ad");
                Assert.AreEqual(0, rewards, reason.ToString());
                Assert.AreEqual(0, closed, $"{reason}: not an ad closed");
                Assert.AreEqual(1, cancelled, reason.ToString());
                Assert.IsFalse(gate.Open, $"{reason}: the popup is closed");
                Assert.IsTrue(run.CanContinue && !run.lifelineUsed, $"{reason}: the lifeline is still there");
                popup.Cancel(reason);   // a late second cancel changes nothing
                Assert.AreEqual(1, cancelled);
            }
        }

        [Test]
        public void WatchAd_StartsTheUnchangedFlow_RewardOnce_EvenWithADoubleTap()
        {
            // the real controller behind the gate: the reward only when the network says earned, once
            var net = new EarningNetwork();
            var controller = new RewardedAdController(net, new Host());
            controller.Start();
            var popup = new FakePopup();
            var log = new List<string>();
            var gate = new RewardedAdGate(() => controller, popup) { Diagnostic = log.Add };
            int rewards = 0;
            Assert.IsTrue(gate.Request(RewardedAdUse.Hint, () => rewards++, null));
            var confirm = popup.Confirm;
            confirm();
            confirm();   // double tap on "Watch ad"
            Assert.AreEqual(1, net.Shows, "one ad only");
            Assert.IsTrue(controller.IsShowing);
            net.Earned(); net.Earned(); net.Closed();
            controller.Tick(0.02f, true); controller.Tick(0.02f, true);
            Assert.AreEqual(1, rewards, "the reward once");
            Assert.IsFalse(controller.IsShowing);
            CollectionAssert.AreEqual(new[] { "confirm-shown use=hint", "confirm-accepted use=hint" }, log);
        }

        sealed class EarningNetwork : IRewardedAdProvider
        {
            public bool IsReady => true;
            public bool IsLoading => false;
            public int Shows;
            public Action Earned, Closed;
            public void Load(Action<bool> done) => done(true);
            public void Show(Action earned, Action closed, Action failed) { Shows++; Earned = earned; Closed = closed; }
        }

        [Test]
        public void NoDoublePopup_NoPopupDuringAnAd_NotReadyShowsTheExistingMessage()
        {
            var ads = new FakeAds();
            var popup = new FakePopup();
            var gate = new RewardedAdGate(() => ads, popup);
            Assert.IsTrue(gate.Request(RewardedAdUse.ChangeLevel, null, null));
            Assert.IsFalse(gate.Request(RewardedAdUse.ChangeLevel, null, null), "second tap: ignored");
            Assert.IsFalse(gate.Request(RewardedAdUse.Hint, null, null));
            Assert.AreEqual(1, popup.Presented);
            popup.Cancel(AdConfirmCancel.Back);

            ads.Showing = true;
            Assert.IsFalse(gate.Request(RewardedAdUse.Hint, null, null), "an ad on screen: no popup");
            Assert.AreEqual(1, popup.Presented);
            Assert.AreEqual(0, ads.Shows);
            ads.Showing = false;

            // no ad loaded: no popup, the service answers as before ("not available"), no reward
            var net = new Network { IsReady = false };
            var host = new Host();
            var controller = new RewardedAdController(net, host);
            controller.Start();
            Assert.IsFalse(controller.CanShowNow);
            var real = new RewardedAdGate(() => controller, popup);
            int rewards = 0, failed = 0;
            Assert.IsFalse(real.Request(RewardedAdUse.Continue, () => rewards++, () => failed++));
            Assert.AreEqual(1, popup.Presented, "no popup for an ad that is not there");
            Assert.AreEqual(1, host.NotAvailable, "the existing message");
            Assert.AreEqual(0, net.Shows);
            Assert.AreEqual(0, rewards);
            Assert.AreEqual(1, failed);
            net.IsReady = true;
            Assert.IsTrue(controller.CanShowNow);
            Assert.IsTrue(real.Request(RewardedAdUse.Continue, null, null), "ad loaded: the popup");
        }

        [Test]
        public void GameScreen_PopupOpen_StoryChallengeAndDailyUnchanged_BackAndOutsideCancel()
        {
            var go = new GameObject("ErNa020Canvas", typeof(RectTransform));
            try
            {
                go.AddComponent<Canvas>();
                var root = (RectTransform)go.transform;
                root.sizeDelta = new Vector2(1080, 1920);
                var ads = new FakeAds();
                var ctx = new AppServices
                {
                    Loc = LocalizationLoader.Load(Language.Italian),
                    Data = new SaveData(),
                    Games = GameRegistry.Discover(),
                    Style = AssetDatabase.LoadAssetAtPath<UiKitStyle>(UiKitAssets.StylePath),
                    Icons = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.IconLibraryPath),
                    Cards = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.CardLibraryPath),
                    Puzzle = AssetDatabase.LoadAssetAtPath<PuzzleConfig>(ConfigAssets.PuzzleConfigPath),
                    Themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ConfigAssets.ThemeConfigPath),
                    Clock = () => new DateTime(2026, 11, 17, 12, 0, 0),
                    Ads = ads,
                };
                Assume.That(ctx.Style != null && ctx.Icons != null && ctx.Puzzle != null, "UI kit assets (Setup > Apply All)");
                var manager = AppUi.Build(ctx, root);
                var popup = ctx.AdConfirm;
                var game = manager.Get<GameScreen>(ScreenIds.Game);
                var module = ctx.Games.FindModule("plumber");

                // Story, light bulb: popup, Cancel -> no hint, no move
                game.StartLevel(module, 5);
                manager.PushImmediate(ScreenIds.Game);
                game.Board.SnapVisuals();
                game.RequestReward(RewardedAdUse.Hint);
                Assert.IsTrue(popup.Showing);
                Assert.AreEqual(RewardedAdUse.Hint, popup.Use);
                popup.CancelButton.onClick.Invoke();
                Assert.IsFalse(popup.Showing);
                Assert.IsFalse(game.Board.HintUsed);
                Assert.AreEqual(0, game.Board.Session.MovesMade);
                Assert.AreEqual(0, ads.Shows);

                // Challenge, change level with 0 moves: the popup changes nothing; Back closes it (no pause)
                var run = ChallengeRunState.Start("plumber", 4242);
                run.SetLevel(ChallengeRules.Generate(module.Challenge, run.runSeed, 5, 0));
                ctx.Data.challenge.SetRun(run);
                game.StartChallenge(module, run);
                game.Board.SnapVisuals();
                string before = JsonUtility.ToJson(ctx.Data);
                game.RequestReward(RewardedAdUse.ChangeLevel);
                Assert.IsTrue(popup.Showing);
                game.RequestReward(RewardedAdUse.ChangeLevel);   // double tap
                Assert.AreEqual(before, JsonUtility.ToJson(ctx.Data), "the popup changes nothing");
                manager.Back();
                Assert.IsFalse(popup.Showing, "Back = Cancel");
                Assert.IsFalse(game.PauseVisible, "Back went to the popup only");
                Assert.AreEqual(before, JsonUtility.ToJson(ctx.Data));
                Assert.AreEqual(0, ads.Shows);

                // Challenge lost, Continue: tap outside = Cancel, the lifeline stays
                game.RequestReward(RewardedAdUse.ChangeLevel);
                popup.Cancel(AdConfirmCancel.Outside);
                Assert.AreEqual(0, ads.Shows);
                run.OnFailed();
                game.ShowRunOver(run, false);
                before = JsonUtility.ToJson(ctx.Data);
                game.RequestReward(RewardedAdUse.Continue);
                Assert.AreEqual(RewardedAdUse.Continue, popup.Use);
                Assert.IsTrue(run.lost && run.CanContinue && game.EndVisible);
                popup.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();   // the dim layer
                Assert.IsFalse(popup.Showing);
                Assert.AreEqual(before, JsonUtility.ToJson(ctx.Data), "the run and the save are unchanged");
                Assert.IsTrue(run.CanContinue && game.EndVisible);

                // daily challenge lost: "try again" popup, Watch ad -> one ad, the same level again
                var daily = DailyChallenge.Begin(ctx.Data.challenge, "plumber", ctx.Today, DailyChallenge.Steps(module.Challenge));
                game.StartChallenge(module, daily);
                daily.OnFailed();
                game.ShowDailyOver(daily);
                before = JsonUtility.ToJson(ctx.Data);
                game.RequestReward(RewardedAdUse.DailyContinue);
                Assert.AreEqual(RewardedAdUse.DailyContinue, popup.Use);
                Assert.AreEqual(before, JsonUtility.ToJson(ctx.Data), "the daily run is unchanged while the popup is open");
                popup.WatchButton.onClick.Invoke();
                popup.WatchButton.onClick.Invoke();
                Assert.AreEqual(1, ads.Shows, "one ad");
                Assert.IsTrue(daily.lifelineUsed && !daily.lost, "the lifeline used once");
                Assert.IsFalse(game.EndVisible);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
