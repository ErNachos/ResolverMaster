using System;
using System.Linq;
using NUnit.Framework;
using ResolverMaster.Core.Ads;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Notifications;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.Save;
using ResolverMaster.Core.UI.Screens;
using ResolverMaster.Core.Update;
using ResolverMaster.Editor.Validation;

namespace ResolverMaster.Tests
{
    /// <summary>CM-002: chapters 8-10, daily reminder, no minimum in the Story, forced update, ads only on request.</summary>
    public sealed class Cm002Tests
    {
        [Test]
        public void Story_PublishedLevelsUnchanged_NinetyLevels_NewChaptersNeverEasier()
        {
            foreach (var game in LongStoryCheck.Games)
            {
                var levels = LongStoryCheck.Load(game);
                Assert.AreEqual(game.Total, levels.Count, game.Id);
                Assert.AreEqual(game.Fingerprint, LongStoryCheck.FingerprintOf(levels.Take(game.Published)), game.Id + ": published levels");
                for (int i = game.Published; i < levels.Count; i++)
                    Assert.GreaterOrEqual(levels[i].minMoves, levels[i - 1].minMoves, $"{game.Id} level {levels[i].number}");
            }
            // who had finished the 63 levels finds level 64 open
            var module = new ResolverMaster.Games.TrafficJam.TrafficJamModule();
            var progress = new ProgressBlock();
            for (int i = 0; i < LongStory.PublishedLevels; i++) progress.SetBest(StoryProgress.Mode, module.Story.IdOf(i), 1);
            Assert.IsTrue(StoryProgress.IsLevelUnlocked(progress, module.Story, LongStory.PublishedLevels));
        }

        [Test]
        public void Reminder_TodaySkippedOncePlayed_OffOrRefusedPlansNothing_StreakFromTwo()
        {
            var noon = new DateTime(2026, 12, 31, 12, 0, 0);
            var plan = ReminderPlanner.Plan(noon, true, false, null);
            Assert.AreEqual(ReminderPlanner.Days, plan.Count);
            Assert.AreEqual(new DateTime(2026, 12, 31, 18, 0, 0), plan[0].When);
            Assert.AreEqual(new DateTime(2027, 1, 1, 18, 0, 0), ReminderPlanner.Plan(noon, true, true, null)[0].When, "already played today");
            Assert.AreEqual(new DateTime(2027, 1, 1, 18, 0, 0), ReminderPlanner.Plan(noon.AddHours(7), true, false, null)[0].When, "after 18:00");
            Assert.AreEqual(0, ReminderPlanner.Plan(noon, false, false, null).Count, "switched off");

            var data = new SaveData();
            data.challenge.daily.Add(new DailyStats { game = "plumber", lastCompletedDay = 20261231, lastStartedDay = 20261231, streak = 3 });
            Assert.IsTrue(ReminderPlanner.PlayedOn(data, 20261231));
            Assert.IsFalse(ReminderPlanner.PlayedOn(data, 20270101), "a new day");
            Assert.AreEqual(3, ReminderPlanner.StreakOn(data, 20270101));
            Assert.AreEqual(0, ReminderPlanner.StreakOn(data, 20270102), "the streak is over");

            var phone = new FakeNotifications { Grant = false };
            var reminder = new DailyReminder(phone, data, () => LocalizationLoader.Load(Language.Italian), () => noon, null);
            Assert.IsTrue(reminder.ShouldAsk);
            reminder.Enable(null);
            Assert.IsFalse(reminder.IsOn, "permission refused");
            Assert.AreEqual(0, phone.Scheduled);
            Assert.IsFalse(reminder.ShouldAsk, "never asked again on its own");
            phone.Grant = true;
            reminder.Enable(null);
            Assert.AreEqual(ReminderPlanner.Days, phone.Scheduled);
        }

        [Test]
        public void Story_ShowsNoMinimum_ChallengeStillDoes()
        {
            foreach (var language in LanguageCodes.All)
            {
                var loc = LocalizationLoader.Load(language);
                foreach (var text in new[] { GameScreen.MovesLabel(loc, GameMode.Story, 7, 33, 0), GameScreen.WinLabel(loc, GameMode.Story, 7, 33) })
                {
                    StringAssert.Contains("7", text);
                    StringAssert.DoesNotContain("33", text);
                    StringAssert.DoesNotContain("min", text.ToLowerInvariant());
                }
                StringAssert.Contains("33", GameScreen.MovesLabel(loc, GameMode.Challenge, 7, 33, 40));
                StringAssert.Contains("33", GameScreen.WinLabel(loc, GameMode.Challenge, 7, 33));
            }
        }

        [Test]
        public void Update_BlocksOnlyWhenRefused_NeverOnErrorOrSilence_WaitsForAMenu()
        {
            var store = new FakeStore();
            bool menu = false;
            var gate = new ForceUpdateGate(store, () => menu);
            var newer = new AppUpdateStatus { Available = true };

            gate.Check();
            store.Answer(newer);
            Assert.AreEqual(0, store.Started, "a level is being played");
            menu = true;
            gate.Tick(0.1f);
            Assert.AreEqual(1, store.Started);
            store.Finish(AppUpdateResult.Cancelled);
            Assert.IsTrue(gate.Blocked);

            gate.Check();   // the button, now offline
            store.Answer(null);
            Assert.IsFalse(gate.Blocked);

            gate.Check();
            gate.Tick(ForceUpdateGate.CheckTimeout + 1f);
            store.Answer(newer);   // too late
            Assert.AreEqual(1, store.Started);
            Assert.IsFalse(gate.Blocked);

            gate.Check();
            store.Answer(new AppUpdateStatus { InProgress = true });
            Assert.AreEqual(2, store.Started, "a half done update is resumed");
            store.Finish(AppUpdateResult.Failed);
            Assert.IsFalse(gate.Blocked);
        }

        [Test]
        public void Ads_NothingStartsBeforeThePlayerConfirms()
        {
            var ads = new FakeAds();
            var popup = new FakePopup();
            var gate = new RewardedAdGate(() => ads, popup);
            Assert.IsTrue(gate.Request(RewardedAdUse.Hint, () => { }, () => { }));
            Assert.AreEqual(0, ads.Shown, "the popup only");
            popup.Cancel(AdConfirmCancel.Button);
            Assert.AreEqual(0, ads.Shown);
            gate.Request(RewardedAdUse.Hint, () => { }, () => { });
            popup.Confirm();
            Assert.AreEqual(1, ads.Shown);
            Assert.IsTrue(AdFormatCheck.Forbidden.IsMatch("InterstitialAd.Load(id, request, done);"));
            var report = new ValidationReport();
            new AdFormatCheck().Run(report);
            Assert.IsEmpty(report.Errors, "only rewarded ads in the project");
        }

        sealed class FakeNotifications : ILocalNotifications
        {
            public bool Grant;
            public int Scheduled;
            public bool Allowed { get; private set; }

            public void RequestPermission(Action<bool> done)
            {
                Allowed = Grant;
                done(Grant);
            }

            public void CancelAll() => Scheduled = 0;
            public void Schedule(int id, DateTime when, string title, string text) => Scheduled++;
        }

        sealed class FakeStore : IAppUpdateService
        {
            Action<AppUpdateStatus?> _check;
            Action<AppUpdateResult> _finish;
            public int Started;

            public void Check(Action<AppUpdateStatus?> done) => _check = done;

            public void StartImmediate(Action<AppUpdateResult> finished)
            {
                Started++;
                _finish = finished;
            }

            public void Answer(AppUpdateStatus? status) => _check(status);
            public void Finish(AppUpdateResult result) => _finish(result);
        }

        sealed class FakeAds : IRewardedAdService
        {
            public int Shown;
            public bool IsAvailable => true;
            public bool IsShowing => false;
            public void Show(Action onRewarded, Action onFailedOrClosed) => Shown++;
        }

        sealed class FakePopup : IAdConfirmPresenter
        {
            Action _confirm;
            Action<AdConfirmCancel> _cancel;
            public bool Showing { get; private set; }

            public void Present(RewardedAdUse use, Action confirm, Action<AdConfirmCancel> cancel)
            {
                Showing = true;
                _confirm = confirm;
                _cancel = cancel;
            }

            public void Confirm()
            {
                Showing = false;
                _confirm();
            }

            public void Cancel(AdConfirmCancel reason)
            {
                Showing = false;
                _cancel(reason);
            }
        }
    }
}
