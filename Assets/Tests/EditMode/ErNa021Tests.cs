using System;
using System.Collections.Generic;
using NUnit.Framework;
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
using ResolverMaster.Games.Penguin;
using ResolverMaster.Games.Plumber;
using ResolverMaster.Games.TrafficJam;
using UnityEditor;
using UnityEngine;

namespace ResolverMaster.Tests
{
    /// <summary>ErNa-021: Home with the records only, and the Challenge curve moved up (the daily challenge unchanged).</summary>
    public sealed class ErNa021Tests
    {
        /// <summary>Least minimum moves of the first Challenge level.</summary>
        const int FirstLevelMinimum = 8;

        /// <summary>The three games: the Challenge and daily tables of the parameter files, their class defaults, and a source.</summary>
        sealed class Game
        {
            public string Id;
            public DifficultyTable Challenge, Daily, ChallengeDefault, DailyDefault;
            public IChallengeSource Source, OldSource;
        }

        static List<Game> Games()
        {
            var plumber = AssetDatabase.LoadAssetAtPath<PlumberConfig>(ConfigAssets.PlumberConfigPath);
            var traffic = AssetDatabase.LoadAssetAtPath<TrafficJamConfig>(ConfigAssets.TrafficJamConfigPath);
            var penguin = AssetDatabase.LoadAssetAtPath<PenguinConfig>(ConfigAssets.PenguinConfigPath);
            Assume.That(plumber != null && traffic != null && penguin != null, "game parameter files");
            return new List<Game>
            {
                new Game
                {
                    Id = PlumberModule.Id, Challenge = plumber.challengeDifficulty, Daily = plumber.dailyDifficulty,
                    ChallengeDefault = PlumberDifficulty.Challenge(), DailyDefault = PlumberDifficulty.Daily(),
                    Source = new PlumberChallenge(plumber.challengeDifficulty, plumber.challenge, plumber.challengeMaxAttempts, plumber.dailyDifficulty),
                    OldSource = new PlumberChallenge(plumber.dailyDifficulty, plumber.challenge, plumber.challengeMaxAttempts),
                },
                new Game
                {
                    Id = TrafficJamModule.Id, Challenge = traffic.challengeDifficulty, Daily = traffic.dailyDifficulty,
                    ChallengeDefault = TrafficDifficulty.Challenge(), DailyDefault = TrafficDifficulty.Daily(),
                    Source = new TrafficChallenge(traffic.challengeDifficulty, traffic.challenge, traffic.challengeMaxAttempts, traffic.challengeMaxStates,
                        traffic.maxMinMoves, traffic.climbSteps, traffic.dailyDifficulty),
                    OldSource = new TrafficChallenge(traffic.dailyDifficulty, traffic.challenge, traffic.challengeMaxAttempts, traffic.challengeMaxStates,
                        traffic.maxMinMoves, traffic.climbSteps),
                },
                new Game
                {
                    Id = PenguinModule.Id, Challenge = penguin.challengeDifficulty, Daily = penguin.dailyDifficulty,
                    ChallengeDefault = PenguinDifficulty.Challenge(), DailyDefault = PenguinDifficulty.Daily(),
                    Source = penguin.CreateChallenge(),
                    OldSource = new PenguinChallenge(penguin.dailyDifficulty, penguin.challenge, penguin.challengeMaxAttempts, penguin.challengeMaxStates,
                        penguin.maxMinMoves, penguin.climbSteps),
                },
            };
        }

        [Test]
        public void Home_CardsOpenOnlyTheModeChoice_AndShowTheSavedRecordsOrADash()
        {
            var go = new GameObject("ErNa021Canvas", typeof(RectTransform));
            try
            {
                go.AddComponent<Canvas>();
                var root = (RectTransform)go.transform;
                root.sizeDelta = new Vector2(1080, 1920);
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
                    Clock = () => new DateTime(2026, 12, 7, 12, 0, 0),
                };
                Assume.That(ctx.Style != null && ctx.Icons != null && ctx.Puzzle != null, "UI kit assets (Setup > Apply All)");
                // a Challenge record and a best streak for the Plumber only; a run in progress for Traffic jam (never shown in Home)
                ctx.Data.challenge.SubmitScore(PlumberModule.Id, 41, 17);
                ctx.Data.challenge.DailyFor(PlumberModule.Id).bestStreak = 6;
                ctx.Data.challenge.DailyFor(PlumberModule.Id).streak = 2;
                ctx.Data.challenge.SetRun(ChallengeRunState.Start(TrafficJamModule.Id, 7));
                var manager = AppUi.Build(ctx, root);
                var home = manager.Get<HomeScreen>(ScreenIds.Home);
                home.OnShow();

                foreach (var game in ctx.Games.Games)
                {
                    var card = home.CardOf(game.Id);
                    Assert.IsNotNull(card, game.Id);
                    // the whole card is the only thing to tap: no Challenge, daily or other button inside it
                    var selectables = card.GetComponentsInChildren<UnityEngine.UI.Selectable>(true);
                    Assert.AreEqual(1, selectables.Length, $"{game.Id}: only the card can be tapped");
                    Assert.AreSame(card.gameObject, selectables[0].gameObject);
                    Assert.IsNull(card.GetComponentInChildren<Pulse>(true), $"{game.Id}: no pulsing Challenge button");
                }
                Assert.AreEqual("41", home.ChallengeRecordText(PlumberModule.Id));
                Assert.AreEqual("6", home.StreakRecordText(PlumberModule.Id));
                Assert.AreEqual(HomeRecords.Missing, home.ChallengeRecordText(TrafficJamModule.Id), "a run in progress is not a record");
                Assert.AreEqual(HomeRecords.Missing, home.StreakRecordText(TrafficJamModule.Id));
                Assert.AreEqual(HomeRecords.Missing, home.ChallengeRecordText(PenguinModule.Id));
                Assert.AreEqual(HomeRecords.Missing, home.StreakRecordText(PenguinModule.Id));

                // tapping the centred card opens the mode choice of that game, nothing else
                home.ShowCard(0);
                home.CardOf(ctx.Games.Games[0].Id).onClick.Invoke();
                Assert.AreEqual(ScreenIds.ModeSelect, manager.Top.Id);
                Assert.AreEqual(ctx.Games.Games[0].Id, manager.Get<ModeSelectScreen>(ScreenIds.ModeSelect).Game.Id);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ChallengeTables_ParameterFilesMatchTheClasses_StepsNeverGetEasier_DailyTableIsTheOldOne()
        {
            foreach (var g in Games())
            {
                Assert.AreEqual(JsonUtility.ToJson(g.ChallengeDefault), JsonUtility.ToJson(g.Challenge), $"{g.Id}: Challenge table of the file");
                Assert.AreEqual(JsonUtility.ToJson(g.DailyDefault), JsonUtility.ToJson(g.Daily), $"{g.Id}: daily table of the file");
                var tiers = g.Challenge.tiers;
                Assert.GreaterOrEqual(tiers[0].Get("minMoves").min, FirstLevelMinimum, g.Id);
                for (int i = 1; i < tiers.Count; i++)
                {
                    Assert.AreEqual(tiers[i - 1].lastLevel + 1, tiers[i].firstLevel, $"{g.Id}: steps follow each other");
                    Assert.GreaterOrEqual(tiers[i].Get("minMoves").min, tiers[i - 1].Get("minMoves").min, $"{g.Id} {tiers[i].id}: least minimum");
                    Assert.GreaterOrEqual(tiers[i].Get("minMoves").max, tiers[i - 1].Get("minMoves").max, $"{g.Id} {tiers[i].id}: top minimum");
                    Assert.GreaterOrEqual(tiers[i].Get("cols").min, tiers[i - 1].Get("cols").min, $"{g.Id} {tiers[i].id}: grid");
                }
                // the daily challenge takes its steps from the daily table: the same ids, indices and number of steps as before
                CollectionAssert.AreEqual(DailyChallenge.Steps(g.OldSource), DailyChallenge.Steps(g.Source), g.Id);
            }
        }

        [Test]
        public void DailyChallenge_SameLevelsAsBeforeTheNewCurve()
        {
            foreach (var g in Games())
            {
                var steps = DailyChallenge.Steps(g.Source);
                Assert.AreEqual(DailyChallenge.Levels, steps.Count, g.Id);
                int seed = DailyChallenge.RunSeed(20261207);
                for (int n = 1; n <= steps.Count; n += 2)
                {
                    var now = ChallengeRules.Generate(g.Source, seed, n, 0, steps[n - 1]);
                    var before = ChallengeRules.Generate(g.OldSource, seed, n, 0, steps[n - 1]);
                    Assert.AreEqual(before.data, now.data, $"{g.Id} daily level {n}");
                    Assert.AreEqual(before.minMoves, now.minMoves);
                    Assert.AreEqual(before.maxMoves, now.maxMoves, $"{g.Id} daily level {n}: same margin");
                    Assert.AreEqual(before.tierId, now.tierId);
                }
            }
        }

        [Test]
        public void ChallengeFirstLevel_AtLeastEightMoves_ForManySeeds()
        {
            foreach (var g in Games())
            {
                for (int i = 0; i < 12; i++)
                {
                    int runSeed = 1000 + 7919 * i;
                    var level = ChallengeRules.Generate(g.Source, runSeed, 1, 0);
                    Assert.GreaterOrEqual(level.minMoves, FirstLevelMinimum, $"{g.Id} run seed {runSeed}");
                    Assert.Greater(level.maxMoves, level.minMoves);
                    // "Change level" gives another level of the same step
                    Assert.GreaterOrEqual(ChallengeRules.Generate(g.Source, runSeed, 1, 1).minMoves, FirstLevelMinimum, $"{g.Id} change");
                }
            }
        }

        [Test]
        public void SavedRun_WithALevelOfTheOldCurve_ResumesUnchanged_ThenTheNewCurve()
        {
            foreach (var g in Games())
            {
                // a run saved before ErNa-021 on level 5 (old curve: few moves), with two moves made
                var run = ChallengeRunState.Start(g.Id, 4242);
                run.SetLevel(ChallengeRules.Generate(g.OldSource, run.runSeed, 5, 0));
                run.OnMove(0);
                run.OnMove(1);
                run.stars = 11;
                run.levelsCleared = 4;
                var data = new SaveData();
                data.challenge.SetRun(run);
                var loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(data)).challenge.ActiveRun(g.Id);

                Assert.IsNotNull(loaded, g.Id);
                Assert.IsTrue(loaded.HasLevel);
                Assert.AreEqual(run.levelData, loaded.levelData, $"{g.Id}: the level in progress stays the saved one");
                Assert.AreEqual(run.minMoves, loaded.minMoves);
                Assert.AreEqual(run.maxMoves, loaded.maxMoves);
                Assert.AreEqual(2, loaded.moves);
                Assert.AreEqual(11, loaded.stars);
                // the next level comes from the new curve
                var next = ChallengeRules.Generate(g.Source, loaded.runSeed, loaded.level + 1, 0);
                Assert.GreaterOrEqual(next.minMoves, g.Challenge.ForLevel(6).Get("minMoves").min, g.Id);
                loaded.SetLevel(next);
                Assert.AreEqual(6, loaded.level);
                Assert.AreEqual(0, loaded.moves);
                Assert.AreEqual(11, loaded.stars, "the score of the run is kept");
            }
        }
    }
}
