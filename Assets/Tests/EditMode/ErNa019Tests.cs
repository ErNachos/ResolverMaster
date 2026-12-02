using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Guide;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.Save;

namespace ResolverMaster.Tests
{
    /// <summary>ErNa-019: the tutorials (introduction to the 3 modes, rules of each game).</summary>
    public sealed class ErNa019TutorialTests
    {
        [Test]
        public void SeenState_SavedAndLoaded_OlderSaveSeesNothingYet()
        {
            var data = new SaveData();
            TutorialRules.MarkIntroSeen(data);
            TutorialRules.MarkGameSeen(data, "plumber");
            var back = SaveSerializer.FromJson(SaveSerializer.ToJson(data));
            Assert.IsTrue(back.tutorial.modesSeen);
            CollectionAssert.AreEquivalent(new[] { "plumber" }, back.tutorial.gamesSeen);
            Assert.IsFalse(TutorialRules.ShouldShowGame(back, "plumber"));
            Assert.IsTrue(TutorialRules.ShouldShowGame(back, "penguin"));

            // a save written before ErNa-019 (with progress, no tutorial block): the introduction shows once, the data stay
            var old = SaveSerializer.FromJson("{\"version\":1,\"home\":{\"selectedGame\":\"trafficjam\"}}");
            Assert.IsNotNull(old.tutorial);
            Assert.IsTrue(TutorialRules.ShouldShowIntro(old));
            Assert.AreEqual("trafficjam", old.home.selectedGame);
        }

        [Test]
        public void Intro_OpensByItselfOnlyOnce_GameRulesOncePerGame()
        {
            var data = new SaveData();
            Assert.IsTrue(TutorialRules.ShouldShowIntro(data), "first start: the introduction opens");
            TutorialRules.MarkIntroSeen(data);   // skipped or read to the end
            Assert.IsFalse(TutorialRules.ShouldShowIntro(data), "never again by itself");
            TutorialRules.MarkIntroSeen(data);
            Assert.IsFalse(TutorialRules.ShouldShowIntro(data));
            Assert.IsTrue(TutorialRules.ShouldShowGame(data, "trafficjam"));
            TutorialRules.MarkGameSeen(data, "trafficjam");
            TutorialRules.MarkGameSeen(data, "trafficjam");
            Assert.AreEqual(1, data.tutorial.gamesSeen.Count);
            Assert.IsFalse(TutorialRules.ShouldShowGame(data, "trafficjam"));
            Assert.IsFalse(TutorialRules.ShouldShowGame(data, null));
        }

        [Test]
        public void ReplayTutorial_NeverTouchesTheGamesData()
        {
            var data = new SaveData();
            data.progress.SetBest(StoryProgress.Mode, new LevelId("plumber", 2, 4), 3);
            data.challenge.SubmitScore("plumber", 21, 9);
            data.home.selectedGame = "penguin";
            TutorialRules.MarkIntroSeen(data);
            string before = SaveSerializer.ToJson(data);
            // "Replay tutorial" opens the same pages and, when they close, only marks them seen again
            TutorialRules.MarkIntroSeen(data);
            TutorialRules.MarkGameSeen(data, "plumber");
            var after = SaveSerializer.FromJson(SaveSerializer.ToJson(data));
            Assert.AreEqual(3, after.progress.GetStars(StoryProgress.Mode, new LevelId("plumber", 2, 4)));
            Assert.AreEqual(21, after.challenge.Record("plumber").stars);
            Assert.AreEqual("penguin", after.home.selectedGame);
            var restored = SaveSerializer.FromJson(before);
            restored.tutorial = after.tutorial;
            Assert.AreEqual(SaveSerializer.ToJson(restored), SaveSerializer.ToJson(after), "only the tutorial block changes");
        }

        [Test]
        public void EveryTutorialText_InItalianAndEnglish_WithTheNumbersOfTheCode()
        {
            var registry = GameRegistry.Discover();
            var books = new[] { ModeGuide.Build(registry.Games) }
                .Concat(registry.Modules.Where(m => m.Info.Availability == GameAvailability.Available).Select(m => m.Guide)).ToList();
            Assert.AreEqual(1 + registry.Modules.Count(m => m.Info.Availability == GameAvailability.Available), books.Count(b => b != null),
                "the introduction and one guide per game");
            Assert.That(books[0].Pages.Count, Is.InRange(4, 5));
            foreach (var lang in new[] { Language.Italian, Language.English })
            {
                var loc = LocalizationLoader.Load(lang);
                foreach (var book in books)
                {
                    foreach (var key in book.Keys())
                        Assert.IsTrue(loc.Has(lang, key), $"{book.Id}: '{key}' missing in {lang}");
                    foreach (var line in book.Pages.SelectMany(p => p.lines))
                    {
                        string text = GuideNumbers.Format(loc, line, new StarRules());
                        Assert.IsFalse(Regex.IsMatch(text, @"\{\d+\}"), $"{book.Id}: '{line.key}' in {lang} keeps a placeholder: {text}");
                    }
                }
                // the numbers come from the rules in the code
                var lives = books[0].Pages.SelectMany(p => p.lines).First(l => l.key == LocKeys.TutorialChallengeLives);
                StringAssert.Contains(ResolverMaster.Core.Challenge.ChallengeRunState.UndosPerRun.ToString(), GuideNumbers.Format(loc, lives, new StarRules()));
            }
        }
    }
}
