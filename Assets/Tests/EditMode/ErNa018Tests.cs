using System.Linq;
using System.Text;
using NUnit.Framework;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Games.Plumber;

namespace ResolverMaster.Tests
{
    /// <summary>ErNa-018: Plumber chapters 14-18 generated again, much longer (up to 76-80 moves), with the levels 1-117 untouched.</summary>
    public sealed class ErNa018PlumberTests
    {
        const int Frozen = PlumberLevelSet.FrozenLevels;

        static PlumberLevelSet LoadStory()
        {
            var text = UnityEngine.Resources.Load<UnityEngine.TextAsset>(PlumberModule.StoryResourcesPath);
            Assert.IsNotNull(text);
            return UnityEngine.JsonUtility.FromJson<PlumberLevelSet>(text.text);
        }

        [Test]
        public void Story_Chapters14To18_MovesRiseWithoutSawTooth_Level162Between76And80_SavedProgressStillValid()
        {
            var set = LoadStory();
            Assert.AreEqual(162, set.levels.Count);
            Assert.AreEqual(PlumberLevelSet.FrozenFingerprint, PlumberLevelSet.Fingerprint(set.levels, Frozen), "levels 1-117 unchanged");
            var table = PlumberDifficulty.Story();
            for (int i = Frozen; i < set.levels.Count; i++)
            {
                var l = set.levels[i];
                var range = table.ForLevel(l.number).Get(PlumberDifficulty.MinMoves);
                Assert.IsTrue(range.Contains(l.minMoves), $"level {l.number}: {l.minMoves} outside {range}");
                Assert.GreaterOrEqual(l.minMoves, set.levels[i - 1].minMoves, $"level {l.number}: never easier than the level before (also across chapters)");
                Assert.LessOrEqual(l.width, 7, "7 columns: cells of at least ~44 dp on a 360 dp screen");
            }
            Assert.That(set.levels[Frozen].minMoves, Is.GreaterThan(set.levels.Take(Frozen).Max(l => l.minMoves)), "chapter 14 starts above chapter 13");
            Assert.That(set.levels[161].minMoves, Is.InRange(PlumberLevelSet.FinalMinMoves.min, PlumberLevelSet.FinalMinMoves.max));
            Assert.That(set.levels[161].minMoves, Is.InRange(76, 80));

            // stars saved on the replaced levels stay attached to the same stable ids (chapter, index): no error, still unlocking
            var cfg = UnityEngine.ScriptableObject.CreateInstance<PlumberConfig>();
            var book = PlumberModule.BuildBook(set.levels, cfg.chapters);
            var progress = new ResolverMaster.Core.Save.ProgressBlock();
            for (int i = 0; i < 130; i++) progress.SetBest(StoryProgress.Mode, book.IdOf(i), 1 + i % 3);
            Assert.AreEqual(3, progress.GetStars(StoryProgress.Mode, book.IdOf(128)), "level 129 keeps its stars");
            Assert.IsTrue(StoryProgress.IsLevelUnlocked(progress, book, 130));
            Assert.IsFalse(StoryProgress.IsLevelUnlocked(progress, book, 131));
            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Story_Levels118To162_ExactMinimum_NotSolvedAtAGlance()
        {
            var set = LoadStory();
            var table = PlumberDifficulty.Story();
            foreach (var l in set.levels.Skip(Frozen))
            {
                var grid = l.CreateGrid();
                var sol = PlumberSolver.Solve(grid);
                Assert.IsTrue(sol.Solvable, $"level {l.number}: {sol.Reason}");
                Assert.AreEqual(l.minMoves, sol.MinMoves, $"level {l.number}: saved minimum = exact solver");
                var settings = PlumberGenerator.Settings.FromTier(table.ForLevel(l.number), 1);
                Assert.IsTrue(settings.Hard, $"level {l.number}: hardness keys in its tier");
                var hard = PlumberGenerator.Measure(grid, sol);
                Assert.IsTrue(hard.Meets(settings), $"level {l.number}: {hard}");
                Assert.GreaterOrEqual(hard.WrongPercent, 80, $"level {l.number}: most route pieces start wrong");
            }
        }

        [Test]
        public void Level162_StarsHintUndoRestartReplay_WorkWithManyMoves()
        {
            var level = LoadStory().levels[161];
            var rules = new StarRules();
            int min = level.minMoves;
            Assert.AreEqual(3, StarRating.Compute(min, min, rules));
            int two = StarRating.TwoStarLimit(min, rules);
            Assert.AreEqual(min + min * 30 / 100, two, "2 stars up to the minimum + 30%");
            Assert.AreEqual(2, StarRating.Compute(two, min, rules));
            Assert.AreEqual(1, StarRating.Compute(two + 1, min, rules));

            // the optimal solution, tap by tap: exactly the minimum, 3 stars
            var p = new PlumberPuzzle();
            p.Load(level);
            string start = PlumberLevelCodec.Format(p.Grid);
            var sol = PlumberSolver.Solve(p.Grid);
            foreach (int cell in sol.Taps) Assert.IsTrue(p.ApplyMove(cell));
            Assert.AreEqual(min, p.MovesMade);
            var history = p.History.ToList();
            // undo everything: back to the start, then replay (a resumed game) to the same state
            while (p.Undo(out _)) { }
            Assert.AreEqual(0, p.MovesMade);
            Assert.AreEqual(start, PlumberLevelCodec.Format(p.Grid));
            Assert.IsTrue(p.Replay(history));
            Assert.AreEqual(min, p.MovesMade);
            Assert.IsTrue(p.OpenWater().Success);
            Assert.AreEqual(3, StarRating.Compute(p.MovesMade, min, rules, p.HintUsed));
            p.Load(level);
            foreach (int cell in history.Take(40)) p.ApplyMove(cell);
            p.Restart();
            Assert.AreEqual(0, p.MovesMade);
            Assert.AreEqual(start, PlumberLevelCodec.Format(p.Grid));

            // light bulb only: every hint counts its turns, the total never drops below the minimum, at most 2 stars
            p.Load(level);
            while (p.ApplyHint(out _, out _)) { }
            Assert.IsTrue(p.OpenWater().Success);
            Assert.GreaterOrEqual(p.MovesMade, min);
            Assert.AreEqual(2, StarRating.Compute(p.MovesMade, min, rules, p.HintUsed));
        }

        /// <summary>
        /// SHA-256 of the Challenge levels below, made by the generator before ErNa-018 (same seeds = same levels). ErNa-021: on the old
        /// Challenge table, now the daily table (the daily challenge levels must not change).
        /// </summary>
        const string ChallengeFingerprint = "0b50d1a6dab2b91833bf8fce621b72bf39648a42026fd8e473642968760f0d3e";

        [Test]
        public void Challenge_SameSeeds_SameLevelsAsBeforeErNa018()
        {
            var sb = new StringBuilder();
            foreach (var tier in PlumberDifficulty.Daily().tiers)
                for (int k = 0; k < 3; k++)
                {
                    var r = PlumberGenerator.Generate(PlumberGenerator.Settings.FromTier(tier, 4000), 20261117 + tier.firstLevel * 31 + k, tier.id, tier.firstLevel);
                    sb.Append(tier.id).Append(':').Append(r.Level.cells).Append(':').Append(r.Level.minMoves).Append(';');
                }
            using var sha = System.Security.Cryptography.SHA256.Create();
            var hex = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))) hex.Append(b.ToString("x2"));
            Assert.AreEqual(ChallengeFingerprint, hex.ToString(), "Challenge and daily challenge levels must not change");
        }
    }
}
