using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.Save;
using ResolverMaster.Core.UI;
using ResolverMaster.Games.Plumber;
using ResolverMaster.Games.Penguin;
using ResolverMaster.Games.TrafficJam;
using Object = UnityEngine.Object;

namespace ResolverMaster.Tests
{
    public class Report05Tests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void GeneratedChallengesResumeUndoAndContinueAcrossNewSeeds(int game)
        {
            IChallengeSource source = game == 0
                ? (IChallengeSource)new PlumberChallenge(PlumberDifficulty.Challenge(), new ChallengeSettings(), 4000)
                : game == 1
                    ? new PenguinChallenge(PenguinDifficulty.Challenge(), new ChallengeSettings(), 4000, 10000, 40, 60)
                    : new TrafficChallenge(TrafficDifficulty.Challenge(), new ChallengeSettings(), 1200, 4000, 40, 60);
            foreach (int seed in new[] { 20261128, 20261129, 20261130 })
            foreach (int number in new[] { 1, 8, 47 })
            {
                var level = ChallengeRules.Generate(source, seed, number, 0);
                Assert.IsNotEmpty(level.data);
                Assert.Greater(level.minMoves, 0);
                Assert.GreaterOrEqual(level.maxMoves, level.minMoves + 1);
                if (game == 0)
                    Assert.AreEqual(level.minMoves, PlumberSolver.Solve(PlumberLevelCodec.Parse(level.data)).MinMoves);
                else if (game == 1)
                {
                    var layout = PenguinLayout.Parse(level.data);
                    Assert.AreEqual(level.minMoves, PenguinSpace.Explore(layout, layout.Start).MinMoves);
                }
                else
                {
                    var layout = TrafficLayout.Parse(level.data, out ulong start);
                    Assert.AreEqual(level.minMoves, TrafficSpace.Explore(layout, start).MinMoves);
                }
                Assert.AreEqual(level.data, ChallengeRules.Generate(source, seed, number, 0).data);
                var run = ChallengeRunState.Start("audit" + game, seed); run.SetLevel(level);
                run.OnMove(42); run.rotations = "saved-position";
                run = JsonUtility.FromJson<ChallengeRunState>(JsonUtility.ToJson(run));
                Assert.AreEqual(level.data, run.levelData);
                Assert.AreEqual("saved-position", run.rotations);
                Assert.IsTrue(run.TryUndo(out int move)); Assert.AreEqual(42, move);
                Assert.AreEqual(0, run.moves); Assert.AreEqual(2, run.undosLeft);
                run.OnFailed(); Assert.IsTrue(run.CanContinue);
                Assert.IsTrue(run.Continue()); Assert.AreEqual(3, run.undosLeft);
                Assert.IsFalse(run.Continue());
                run.OnFailed(); Assert.IsTrue(run.over); Assert.IsFalse(run.CanMove);
                Assert.IsFalse(run.CanChangeLevel); Assert.IsFalse(run.CanUndo);
            }
        }

        [Test]
        public void WholeStoryUnlocksSequentiallyWithoutLosingBestOrCrossingGameIds()
        {
            var book = new StoryBook("audit");
            for (int i = 0; i < 3; i++) book.AddChapter(null, 9);
            var progress = new ProgressBlock();
            for (int i = 0; i < 27; i++)
            {
                Assert.IsTrue(StoryProgress.IsLevelUnlocked(progress, book, i));
                Assert.IsFalse(StoryProgress.IsLevelUnlocked(progress, book, i + 1));
                var id = book.IdOf(i);
                Assert.IsTrue(progress.SetBest(StoryProgress.Mode, id, 3));
                Assert.IsFalse(progress.SetBest(StoryProgress.Mode, id, 1));
                progress = JsonUtility.FromJson<ProgressBlock>(JsonUtility.ToJson(progress));
                progress.Sanitize();
                Assert.AreEqual(3, progress.GetStars(StoryProgress.Mode, id));
                Assert.AreEqual(0, progress.GetStars(StoryProgress.Mode, new LevelId("other", id.Chapter, id.Index)));
            }
            foreach (var chapter in book.Chapters) Assert.AreEqual(27, StoryProgress.ChapterStars(progress, book, chapter));
            Assert.IsFalse(StoryProgress.IsLevelUnlocked(progress, book, -1));
        }

        [UnityTest]
        public IEnumerator NavigationPreservesStackDuringRapidInputAndPausedTime()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var root = new GameObject("AuditNavigation05"); float scale = Time.timeScale;
            try
            {
                var manager = root.AddComponent<ScreenManager>(); manager.Init(0.03f);
                AuditScreen05 Add(string id) { var go = new GameObject(id); go.transform.SetParent(root.transform); return go.AddComponent<AuditScreen05>(); }
                var home = Add("home"); var settings = Add("settings");
                manager.Register(home); manager.Register(settings); manager.ShowRoot("home");
                Time.timeScale = 0;
                manager.Push("settings"); manager.Push("home"); manager.Back();
                yield return new WaitForSecondsRealtime(0.08f);
                Assert.AreSame(settings, manager.Top);
                manager.Push("settings"); manager.Push("missing"); Assert.AreSame(settings, manager.Top);
                settings.ConsumeBack = true; manager.Back(); Assert.AreSame(settings, manager.Top);
                settings.ConsumeBack = false; manager.Back(); manager.Back();
                yield return new WaitForSecondsRealtime(0.08f);
                Assert.AreSame(home, manager.Top); Assert.IsTrue(home.gameObject.activeSelf);
                Assert.IsFalse(settings.gameObject.activeSelf); Assert.IsTrue(home.Group.interactable);
            }
            finally { Time.timeScale = scale; Object.DestroyImmediate(root); }
            yield return new ExitPlayMode();
        }
    }

    public class AuditScreen05 : UiScreen
    {
        public override string Id => gameObject.name;
        public bool ConsumeBack;
        public override bool HandleBack() => ConsumeBack;
    }
}
