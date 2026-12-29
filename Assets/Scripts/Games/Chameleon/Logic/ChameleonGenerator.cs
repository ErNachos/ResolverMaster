using System;
using System.Collections.Generic;
using ResolverMaster.Core.Puzzle;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// Cami levels from a seed, within a number of attempts (never a time limit): a random grid, kept only when its exact minimum is in
    /// the range and it is not trivial. The share of squares copying a neighbor moves up and down to steer towards the range.
    /// </summary>
    public static class ChameleonGenerator
    {
        public sealed class Settings
        {
            public int Width = 5, Height = 6, Colors = 3, Stones;
            /// <summary>Stones in straight walls that make corridors, instead of scattered ones.</summary>
            public bool Walls;
            public int MinMoves = 3, MaxMoves = 3;
            public int MaxAttempts = 400, MaxStates = 200000;
            /// <summary>CM-002: also reject a level that "always take the most squares" solves almost in the minimum (new Story chapters).</summary>
            public bool RejectGreedy;

            public static Settings FromTier(DifficultyTier tier, int maxAttempts, int maxStates)
            {
                var moves = tier.Get(ChameleonDifficulty.MinMoves);
                return new Settings
                {
                    Width = tier.Get(ChameleonDifficulty.Cols).min,
                    Height = tier.Get(ChameleonDifficulty.Rows).min,
                    Colors = tier.Get(ChameleonDifficulty.Colors).min,
                    Stones = tier.GetOr(ChameleonDifficulty.Stones, 0).min,
                    Walls = tier.GetOr(ChameleonDifficulty.Walls, 0).min > 0,
                    MinMoves = moves.min, MaxMoves = moves.max,
                    MaxAttempts = maxAttempts, MaxStates = maxStates,
                };
            }
        }

        public sealed class Result
        {
            public ChameleonLayout Layout;
            public List<int> Solution;
            public int Attempts;
            public int MinMoves => Solution.Count;
        }

        /// <summary>The largest group of one color at the start (squares).</summary>
        public static int MaxRegion(int cells) => Math.Max(7, cells / 10);
        /// <summary>The largest zone Cami starts with.</summary>
        public const int MaxStartRegion = 3;
        /// <summary>How many moves more than the minimum the "colors in turn" player must need at least.</summary>
        public static int TrivialMargin(int minMoves) => Math.Max(1, minMoves / 8);

        public static Result Generate(Settings s, int seed)
        {
            var random = new SeededRandom(seed);
            int copy = 20;   // percent of squares taking the color of a neighbor
            for (int attempt = 1; attempt <= s.MaxAttempts; attempt++)
            {
                var layout = Draft(s, random, copy);
                if (layout == null) continue;
                var graph = new ChameleonGraph(layout);
                if (!GroupsFit(graph) || layout.ColorCount != s.Colors) continue;
                if (graph.Bound(graph.Start) > s.MaxMoves)
                {
                    copy = Math.Min(75, copy + 3);
                    continue;
                }
                var quick = ChameleonSolver.Quick(graph, graph.Start, 8);
                if (quick.Count < s.MinMoves)
                {
                    copy = Math.Max(0, copy - 3);
                    continue;
                }
                if (quick.Count > s.MaxMoves + 3)
                {
                    copy = Math.Min(75, copy + 3);
                    continue;
                }
                var solution = ChameleonSolver.Solve(graph, graph.Start, s.MaxStates, s.MaxMoves);
                if (solution == null) continue;
                if (solution.Count < s.MinMoves)
                {
                    copy = Math.Max(0, copy - 3);
                    continue;
                }
                if (ChameleonSolver.InTurn(graph) < solution.Count + TrivialMargin(solution.Count)) continue;
                if (s.RejectGreedy && ChameleonSolver.Quick(graph, graph.Start, 1) is { } greedy && greedy.Count < solution.Count + 2) continue;
                return new Result { Layout = layout, Solution = solution, Attempts = attempt };
            }
            throw new InvalidOperationException($"Cami: no level within {s.MaxAttempts} attempts (seed {seed})");
        }

        public static bool GroupsFit(ChameleonGraph graph)
        {
            if (graph.Size[0] > MaxStartRegion) return false;
            int max = MaxRegion(graph.Layout.CellCount - graph.Layout.StoneCount);
            foreach (var size in graph.Size)
                if (size > max) return false;
            return true;
        }

        /// <summary>A random grid; null when the stones cut some squares off.</summary>
        static ChameleonLayout Draft(Settings s, SeededRandom random, int copy)
        {
            int w = s.Width, h = s.Height, n = w * h;
            var palette = new List<int>();
            for (int i = 0; i < ChameleonLayout.PaletteSize; i++) palette.Add(i);
            random.Shuffle(palette);
            var cells = new sbyte[n];
            var stone = new bool[n];
            int placed = 0;
            for (int guard = 0; placed < s.Stones && guard < 400; guard++)
            {
                int x = random.Next(w), y = random.Next(h);
                int length = s.Walls ? random.Range(2, 4) : 1;
                bool across = random.Next(2) == 0;
                for (int k = 0; k < length && placed < s.Stones; k++)
                {
                    int cx = across ? x + k : x, cy = across ? y : y + k;
                    if (cx >= w || cy >= h || cx + cy <= 1 || stone[cy * w + cx]) continue;
                    stone[cy * w + cx] = true;
                    placed++;
                }
            }
            for (int c = 0; c < n; c++)
            {
                if (stone[c])
                {
                    cells[c] = ChameleonLayout.Stone;
                    continue;
                }
                int color = -1;
                if (random.Next(100) < copy)
                {
                    bool left = c % w > 0 && !stone[c - 1], up = c >= w && !stone[c - w];
                    if (left && up) color = cells[random.Next(2) == 0 ? c - 1 : c - w];
                    else if (left) color = cells[c - 1];
                    else if (up) color = cells[c - w];
                }
                cells[c] = (sbyte)(color >= 0 ? color : palette[random.Next(s.Colors)]);
            }
            var layout = new ChameleonLayout(w, h, cells);
            return Connected(layout) ? layout : null;
        }

        /// <summary>Every square that is not a stone can be reached from Cami's.</summary>
        public static bool Connected(ChameleonLayout layout)
        {
            var seen = new bool[layout.CellCount];
            var stack = new Stack<int>();
            stack.Push(0);
            seen[0] = true;
            int count = 0;
            while (stack.Count > 0)
            {
                int c = stack.Pop();
                count++;
                for (int d = 0; d < 4; d++)
                {
                    int n = layout.Neighbor(c, d);
                    if (n < 0 || seen[n] || layout.IsStone(n)) continue;
                    seen[n] = true;
                    stack.Push(n);
                }
            }
            return count == layout.CellCount - layout.StoneCount;
        }
    }
}
