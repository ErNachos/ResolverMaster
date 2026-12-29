using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Games.Chameleon;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ResolverMaster.Tests
{
    /// <summary>CM-001, Cami: rules, exact solver, generator, light bulb, undo and resumed Challenge (logic only).</summary>
    public sealed class ChameleonTests
    {
        static ChameleonLevel Level(string cells, int minMoves, string solution = "")
        {
            var layout = ChameleonLayout.Parse(cells);
            return new ChameleonLevel
            {
                number = 1, width = layout.Width, height = layout.Height, minMoves = minMoves, cells = cells, solution = solution,
            };
        }

        static ChameleonPuzzle Puzzle(string cells, int minMoves, string solution = "")
        {
            var p = new ChameleonPuzzle();
            p.Load(Level(cells, minMoves, solution));
            return p;
        }

        static int Solve(string cells)
        {
            var graph = new ChameleonGraph(ChameleonLayout.Parse(cells));
            return ChameleonSolver.Solve(graph, graph.Start, 100000).Count;
        }

        [Test]
        public void OnlyANeighborOfAnotherColorMoves_UndoGoesBack_StonesDoNotCount()
        {
            var p = Puzzle("012/112", 2);
            Assert.IsFalse(p.Tap(0), "Cami's own square");
            Assert.IsFalse(p.Tap(2), "not next to the zone");
            Assert.AreEqual(0, p.MovesMade);
            Assert.IsTrue(p.Tap(1));
            Assert.AreEqual(1, p.ZoneColor);
            Assert.IsTrue(p.InZone(4), "the whole group of that color joins");
            Assert.IsFalse(p.Tap(3), "already in the zone");
            Assert.IsFalse(p.IsSolved);
            Assert.IsTrue(p.Tap(2));
            Assert.IsTrue(p.IsSolved);
            Assert.AreEqual(2, p.MovesMade);
            Assert.IsTrue(p.Undo(out _));
            Assert.IsFalse(p.IsSolved);
            Assert.AreEqual(1, p.ZoneColor);
            Assert.IsTrue(p.Undo(out _));
            Assert.AreEqual(0, p.ZoneColor);
            Assert.IsFalse(p.InZone(1));

            var stones = Puzzle("0#1/011", 1);
            Assert.IsFalse(stones.Tap(1), "a stone");
            Assert.IsTrue(stones.Tap(4));
            Assert.IsTrue(stones.IsSolved, "a stone is not painted and does not count");
        }

        [Test]
        public void TheSolverFindsTheExactMinimum()
        {
            Assert.AreEqual(2, Solve("012/112"));
            Assert.AreEqual(1, Solve("0#1/011"));
            Assert.AreEqual(3, Solve("0121"), "1, 2, 1 along the row");
            Assert.AreEqual(4, Solve("010/101/010"), "one diagonal of the checkerboard per move");
        }

        [Test]
        public void TheLightBulbCountsAndLeadsToTheEnd()
        {
            var p = Puzzle("0121", 3, "121");
            Assert.IsTrue(p.ApplyHintColor(p.FindHint()));
            Assert.IsTrue(p.HintUsed);
            Assert.AreEqual(1, p.CountedMoves);
            Assert.IsTrue(p.ApplyHintColor(p.FindHint()));
            Assert.IsTrue(p.ApplyHintColor(p.FindHint()));
            Assert.IsTrue(p.IsSolved);
            Assert.GreaterOrEqual(p.MovesMade, p.MinMoves);
            Assert.AreEqual(-1, p.FindHint());
        }

        [Test]
        public void TheChallengeStartsAt8MovesAndIsFastDeterministicAndResumes()
        {
            var cfg = ScriptableObject.CreateInstance<ChameleonConfig>();
            var source = cfg.CreateChallenge();
            ChallengeRules.Generate(source, 1, 1, 0);   // warm-up (JIT)
            int previous = 0;
            double slowest = 0;
            for (int n = 1; n <= cfg.challengeDifficulty.LastLevel; n++)
            {
                var watch = Stopwatch.StartNew();
                var level = ChallengeRules.Generate(source, 4242, n, 0);
                slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds);
                if (n == 1) Assert.GreaterOrEqual(level.minMoves, 8);
                Assert.GreaterOrEqual(level.minMoves, previous, "level " + n);
                previous = level.minMoves;
            }
            Debug.Log($"Cami Challenge: slowest level {slowest:0} ms");
            Assert.Less(slowest, 1500, "a Challenge level is generated in well under 2 seconds on a PC");

            var first = ChallengeRules.Generate(source, 4242, 7, 0);
            Assert.AreEqual(first.data, ChallengeRules.Generate(source, 4242, 7, 0).data, "same seed, same level");

            // a run with two moves made, saved and read again: the board gets the same zone back
            var run = ChallengeRunState.Start(ChameleonModule.Id, 4242);
            run.SetLevel(first);
            var played = new ChameleonPuzzle { MoveLimit = run.maxMoves };
            played.Load(ChameleonChallenge.ToLevel(run.level, run.tierId, run.levelSeed, run.levelData, run.minMoves));
            var solution = run.levelData.Split(';')[1];
            foreach (char c in solution.Substring(0, 2))
            {
                Assert.IsTrue(played.ApplyHintColor(c - '0'));
                run.OnMove(c - '0');
            }
            var saved = JsonUtility.FromJson<ChallengeRunState>(JsonUtility.ToJson(run));
            var resumed = new ChameleonPuzzle { MoveLimit = saved.maxMoves };
            resumed.Load(ChameleonChallenge.ToLevel(saved.level, saved.tierId, saved.levelSeed, saved.levelData, saved.minMoves));
            Assert.IsTrue(resumed.ReplayEncoded(saved.undoHistory));
            Assert.AreEqual(played.Zone, resumed.Zone);
            Assert.AreEqual(played.ZoneColor, resumed.ZoneColor);
            Assert.AreEqual(2, resumed.CountedMoves);
            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void TheStoryGeneratorIsDeterministic()
        {
            var cfg = ScriptableObject.CreateInstance<ChameleonConfig>();
            foreach (int n in new[] { 1, 23, 45 })
            {
                var settings = ChameleonGenerator.Settings.FromTier(cfg.storyDifficulty.ForLevel(n), cfg.storyMaxAttempts, cfg.storyMaxStates);
                var a = ChameleonGenerator.Generate(settings, cfg.storySeedBase + n);
                var b = ChameleonGenerator.Generate(settings, cfg.storySeedBase + n);
                Assert.AreEqual(a.Layout.ToString(), b.Layout.ToString());
                CollectionAssert.AreEqual(a.Solution, b.Solution);
                var puzzle = Puzzle(a.Layout.ToString(), a.MinMoves, ChameleonLevel.Encode(a.Solution));
                Assert.IsTrue(puzzle.ReplayEncoded(a.Solution));
                Assert.IsTrue(puzzle.IsSolved, "level " + n);
            }
            UnityEngine.Object.DestroyImmediate(cfg);
        }
    }
}
