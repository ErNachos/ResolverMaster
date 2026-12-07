using System;
using System.Collections.Generic;
using ResolverMaster.Core.Puzzle;

namespace ResolverMaster.Games.Plumber
{
    /// <summary>
    /// Keys of the plumber difficulty tiers. cols / rows: grid columns and rows (ErNa-005: rectangular grids); minMoves: solver minimum; path: pipe cells the water crosses in the
    /// optimal solution; tees / crosses: T and cross pieces on the whole board (on the route or as decoys); sinks: fountains;
    /// colors: water colors (1 = every source and sink blue, 2 = one blue and one orange pair).
    /// The layout follows sinks and colors: 1 sink = one route; 2 sinks, 1 color = a route split by a T; 2 colors = two routes.
    /// </summary>
    public static class PlumberDifficulty
    {
        public const string Cols = "cols";
        public const string Rows = "rows";
        public const string MinMoves = "minMoves";
        public const string Path = "path";
        public const string Tees = "tees";
        public const string Crosses = "crosses";
        public const string Sinks = "sinks";
        public const string Colors = "colors";
        /// <summary>ErNa-006: locked pieces on the grid.</summary>
        public const string Locked = "locked";
        /// <summary>ErNa-006: bridges on the grid (on the routes, where two of them cross).</summary>
        public const string Bridges = "bridges";
        /// <summary>ErNa-006: 1 = the level is impossible when its bridges are crosses (a bridge is needed), 0 = no requirement.</summary>
        public const string NeedBridge = "needBridge";
        /// <summary>
        /// ErNa-009: fountains per color (a tier with this key builds branching routes: each source feeds its fountains through T and
        /// crosses; at least one source feeds 2 or more). With it, <see cref="Sinks"/> is the total number of fountains.
        /// </summary>
        public const string SinksPerColor = "sinksPerColor";
        /// <summary>ErNa-009: crosses used as dividers on the routes (one flow in, three out), also checked on the optimal solution.</summary>
        public const string CrossSplits = "crossSplits";
        /// <summary>ErNa-009: decoy T and crosses off the routes (branching tiers; their total T and crosses are not fixed).</summary>
        public const string Decoys = "decoys";
        /// <summary>
        /// ErNa-018: percent of the turnable pieces on the optimal solution (straight, curve, T, not locked) that start wrong. A tier with
        /// this key also starts most route pieces 2 or 3 taps away and puts its decoys next to the routes (credible alternatives).
        /// </summary>
        public const string Wrong = "wrongPercent";
        /// <summary>ErNa-018: percent of those turnable pieces that need 2 or 3 taps.</summary>
        public const string MultiTap = "multiTapPercent";
        /// <summary>ErNa-018: decisions with 2 or more possible orientations along the solution (<see cref="PlumberSolution.Choices"/>).</summary>
        public const string Choices = "choices";

        static DifficultyRange R(string key, int min, int max) => new DifficultyRange(key, min, max);

        /// <summary>Grid of the old square side n (ErNa-004) in ErNa-005: one more row, two more from 5 up (3x4, 4x5, 5x7, 6x8).</summary>
        public static int RowsFor(int cols) => cols >= 5 ? cols + 2 : cols + 1;

        static DifficultyTier T(string id, int level, int cols, int minLo, int minHi, int pathLo, int pathHi, int teeLo, int teeHi, int sinks, int colors) =>
            DifficultyTable.Tier(id, level, level, R(Cols, cols, cols), R(Rows, RowsFor(cols), RowsFor(cols)), R(MinMoves, minLo, minHi), R(Path, pathLo, pathHi),
                R(Tees, teeLo, teeHi), R(Crosses, 0, 0), R(Sinks, sinks, sinks), R(Colors, colors, colors));

        /// <summary>
        /// A tier of chapters 4-9 (ErNa-006): <paramref name="colors"/> separate routes (one fountain each), decoy T and crosses, locked
        /// pieces, bridges (where routes cross) and whether a bridge must be needed.
        /// </summary>
        static DifficultyTier N(string id, int level, int cols, int colors, int minLo, int minHi, int pathLo, int pathHi, int tees, int crossLo, int crossHi,
            int lockLo, int lockHi, int bridgeLo, int bridgeHi, bool needBridge) =>
            DifficultyTable.Tier(id, level, level, R(Cols, cols, cols), R(Rows, RowsFor(cols), RowsFor(cols)), R(MinMoves, minLo, minHi), R(Path, pathLo, pathHi),
                R(Tees, 0, tees), R(Crosses, crossLo, crossHi), R(Sinks, colors, colors), R(Colors, colors, colors),
                R(Locked, lockLo, lockHi), R(Bridges, bridgeLo, bridgeHi), R(NeedBridge, needBridge ? 1 : 0, needBridge ? 1 : 0));

        /// <summary>
        /// Default Story table (copied into PlumberConfig.asset when it is created; the asset is the one that counts), one tier per level.
        /// Saw-tooth: the difficulty grows inside a chapter and drops at the start of the next one, where the novelty arrives.
        /// Grids (columns x rows): 3x4, 4x5, 5x7, 6x8 (the column below; rows from <see cref="RowsFor"/>).
        /// Chapter 1 (1-9): one route, levels 1-3 need 1/2/3 taps, T only as decoys from level 6.
        /// Chapter 2 (10-18): one source, two fountains, a T on the route; 10-11 easy.
        /// Chapter 3 (19-27): blue and orange routes; 19-20 easy, 6x8 from 23.
        /// ErNa-006, one novelty per chapter, each chapter starting easier than the end of the previous one:
        /// Chapter 4 (28-36, factory): 2 colors, a bridge needed in every level, decoy crosses in the last ones; 5x7 then 6x8.
        /// Chapter 5 (37-45, building site): 2 colors, locked pieces; a needed bridge in the last 3.
        /// Chapter 6 (46-54, harbour): 3 colors, no locked pieces, few bridges (never needed); 46-47 airy (short routes).
        /// Chapter 7 (55-63, mountain): mix of 2-3 colors, bridges, locked pieces, decoy crosses; 7x9 in the last 2.
        /// Chapter 8 (64-72, laboratory): 4 colors; 64-65 short separate routes, then bridges; 6x8 then 7x9.
        /// Chapter 9 (73-81, castle): final mix, 3-4 colors, everything, 7x9. Level 81: minimum 21-23, within the chapter 8 maximum (18) + 30%.
        /// ErNa-009, chapters 10-13: branching routes. ErNa-017, chapters 14-18 (levels 118-162): many locked pieces, more bridges with
        /// more colors, one source to 5-6 fountains, many decoys, four colors with two fountains each.
        /// </summary>
        public static DifficultyTable Story() => new DifficultyTable
        {
            tiers =
            {
                //  id      lvl cols min      path     tees   sinks colors
                T("c1-1",  1, 3,  1,  1,  1,  3, 0, 0, 1, 1),
                T("c1-2",  2, 3,  2,  2,  2,  4, 0, 0, 1, 1),
                T("c1-3",  3, 3,  3,  3,  3,  5, 0, 0, 1, 1),
                T("c1-4",  4, 4,  3,  4,  4,  7, 0, 0, 1, 1),
                T("c1-5",  5, 4,  4,  5,  5,  8, 0, 0, 1, 1),
                T("c1-6",  6, 4,  5,  6,  6,  9, 0, 1, 1, 1),
                T("c1-7",  7, 5,  6,  7,  7, 12, 1, 1, 1, 1),
                T("c1-8",  8, 5,  7,  8,  8, 13, 1, 2, 1, 1),
                T("c1-9",  9, 5,  8, 10,  9, 15, 1, 2, 1, 1),

                T("c2-1", 10, 4,  2,  3,  3,  6, 1, 1, 2, 1),
                T("c2-2", 11, 4,  3,  4,  4,  7, 1, 1, 2, 1),
                T("c2-3", 12, 4,  4,  5,  5,  8, 1, 1, 2, 1),
                T("c2-4", 13, 4,  5,  6,  6,  9, 1, 2, 2, 1),
                T("c2-5", 14, 5,  6,  7,  7, 11, 1, 2, 2, 1),
                T("c2-6", 15, 5,  7,  8,  8, 12, 1, 2, 2, 1),
                T("c2-7", 16, 5,  8,  9,  9, 13, 1, 2, 2, 1),
                T("c2-8", 17, 5,  9, 10, 10, 14, 1, 2, 2, 1),
                T("c2-9", 18, 5, 10, 12, 11, 16, 1, 3, 2, 1),

                T("c3-1", 19, 5,  2,  3,  2,  6, 0, 0, 2, 2),
                T("c3-2", 20, 5,  3,  4,  3,  7, 0, 0, 2, 2),
                T("c3-3", 21, 5,  5,  6,  6, 10, 0, 1, 2, 2),
                T("c3-4", 22, 5,  6,  7,  7, 11, 0, 1, 2, 2),
                T("c3-5", 23, 6,  7,  8,  8, 13, 0, 1, 2, 2),
                T("c3-6", 24, 6,  8,  9,  9, 14, 0, 1, 2, 2),
                T("c3-7", 25, 6,  9, 10, 10, 15, 1, 2, 2, 2),
                T("c3-8", 26, 6, 10, 11, 11, 16, 1, 2, 2, 2),
                T("c3-9", 27, 6, 11, 13, 12, 18, 1, 2, 2, 2),

                //  id      lvl cols col  min      path    tee cross  locked  bridges need
                N("c4-1", 28, 5, 2,  3,  6,  5,  9, 0, 0, 0, 0, 0, 1, 1, true),
                N("c4-2", 29, 5, 2,  4,  7,  6, 10, 0, 0, 0, 0, 0, 1, 1, true),
                N("c4-3", 30, 5, 2,  6,  8,  7, 11, 1, 0, 0, 0, 0, 1, 1, true),
                N("c4-4", 31, 5, 2,  7,  9,  8, 12, 1, 0, 0, 0, 0, 1, 1, true),
                N("c4-5", 32, 6, 2,  8, 10,  9, 14, 1, 0, 0, 0, 0, 1, 2, true),
                N("c4-6", 33, 6, 2,  9, 11, 10, 15, 1, 0, 0, 0, 0, 1, 2, true),
                N("c4-7", 34, 6, 2, 10, 12, 11, 16, 1, 1, 1, 0, 0, 1, 2, true),
                N("c4-8", 35, 6, 2, 11, 13, 12, 17, 2, 1, 1, 0, 0, 1, 2, true),
                N("c4-9", 36, 6, 2, 12, 15, 13, 19, 2, 1, 2, 0, 0, 1, 2, true),

                N("c5-1", 37, 5, 2,  4,  7,  6, 10, 0, 0, 0, 2, 3, 0, 0, false),
                N("c5-2", 38, 5, 2,  5,  8,  7, 11, 0, 0, 0, 2, 3, 0, 0, false),
                N("c5-3", 39, 5, 2,  7,  9,  8, 12, 1, 0, 0, 3, 4, 0, 0, false),
                N("c5-4", 40, 5, 2,  8, 10,  9, 13, 1, 0, 0, 3, 4, 0, 0, false),
                N("c5-5", 41, 6, 2,  9, 11, 10, 15, 1, 0, 0, 3, 5, 0, 0, false),
                N("c5-6", 42, 6, 2, 10, 12, 11, 16, 1, 0, 0, 4, 5, 0, 0, false),
                N("c5-7", 43, 6, 2, 11, 13, 12, 17, 1, 0, 0, 4, 6, 1, 1, true),
                N("c5-8", 44, 6, 2, 12, 14, 13, 18, 2, 0, 0, 4, 6, 1, 1, true),
                N("c5-9", 45, 6, 2, 13, 16, 14, 20, 2, 0, 0, 5, 6, 1, 2, true),

                N("c6-1", 46, 6, 3,  3,  6,  5,  9, 0, 0, 0, 0, 0, 0, 0, false),
                N("c6-2", 47, 6, 3,  5,  7,  6, 10, 0, 0, 0, 0, 0, 0, 0, false),
                N("c6-3", 48, 6, 3,  7,  9,  8, 13, 1, 0, 0, 0, 0, 0, 0, false),
                N("c6-4", 49, 6, 3,  8, 10,  9, 14, 1, 0, 0, 0, 0, 0, 1, false),
                N("c6-5", 50, 6, 3,  9, 11, 10, 15, 1, 0, 0, 0, 0, 0, 0, false),
                N("c6-6", 51, 6, 3, 10, 12, 11, 16, 1, 0, 0, 0, 0, 0, 1, false),
                N("c6-7", 52, 6, 3, 11, 13, 12, 17, 2, 0, 0, 0, 0, 0, 0, false),
                N("c6-8", 53, 6, 3, 12, 14, 13, 18, 2, 0, 0, 0, 0, 0, 1, false),
                N("c6-9", 54, 6, 3, 13, 16, 14, 20, 2, 0, 0, 0, 0, 0, 1, false),

                N("c7-1", 55, 6, 2,  7,  9,  8, 12, 1, 0, 0, 2, 2, 1, 1, true),
                N("c7-2", 56, 6, 3,  8, 10,  9, 14, 1, 1, 1, 0, 0, 0, 0, false),
                N("c7-3", 57, 6, 2, 10, 12, 11, 16, 1, 1, 1, 3, 3, 1, 1, true),
                N("c7-4", 58, 6, 3, 11, 13, 12, 17, 1, 0, 0, 2, 2, 0, 1, false),
                N("c7-5", 59, 6, 2, 12, 14, 13, 18, 2, 1, 1, 0, 0, 1, 2, true),
                N("c7-6", 60, 6, 3, 13, 15, 14, 19, 2, 0, 0, 3, 3, 1, 1, true),
                N("c7-7", 61, 6, 3, 14, 16, 15, 20, 2, 1, 1, 2, 3, 1, 1, true),
                N("c7-8", 62, 7, 3, 15, 17, 16, 22, 2, 1, 1, 3, 3, 1, 1, true),
                N("c7-9", 63, 7, 3, 16, 19, 17, 24, 2, 1, 1, 3, 4, 1, 2, true),

                N("c8-1", 64, 6, 4,  5,  8,  6, 10, 0, 0, 0, 0, 0, 0, 0, false),
                N("c8-2", 65, 6, 4,  7,  9,  8, 12, 0, 0, 0, 0, 0, 0, 0, false),
                N("c8-3", 66, 6, 4,  9, 11, 10, 15, 1, 0, 0, 0, 0, 1, 1, false),
                N("c8-4", 67, 6, 4, 10, 12, 11, 16, 1, 0, 0, 0, 0, 1, 1, true),
                N("c8-5", 68, 7, 4, 12, 14, 13, 18, 1, 0, 0, 0, 0, 1, 1, true),
                N("c8-6", 69, 7, 4, 13, 15, 14, 20, 1, 0, 0, 0, 0, 1, 2, true),
                N("c8-7", 70, 7, 4, 14, 17, 16, 22, 2, 0, 0, 0, 0, 1, 2, true),
                N("c8-8", 71, 7, 4, 16, 19, 18, 24, 2, 0, 0, 0, 0, 1, 2, true),
                N("c8-9", 72, 7, 4, 18, 21, 20, 26, 2, 0, 0, 0, 0, 1, 2, true),

                N("c9-1", 73, 7, 3, 10, 12, 11, 16, 1, 1, 1, 2, 2, 1, 1, true),
                N("c9-2", 74, 7, 4, 11, 13, 12, 17, 1, 0, 0, 0, 0, 1, 1, true),
                N("c9-3", 75, 7, 3, 13, 15, 14, 19, 1, 1, 1, 3, 3, 1, 1, true),
                N("c9-4", 76, 7, 4, 14, 16, 15, 21, 2, 0, 0, 2, 2, 1, 1, true),
                N("c9-5", 77, 7, 3, 16, 18, 17, 23, 2, 1, 1, 3, 3, 1, 2, true),
                N("c9-6", 78, 7, 4, 17, 19, 18, 24, 2, 1, 1, 3, 3, 1, 2, true),
                N("c9-7", 79, 7, 4, 18, 21, 19, 25, 2, 1, 1, 3, 4, 1, 2, true),
                N("c9-8", 80, 7, 4, 20, 23, 21, 27, 2, 1, 1, 3, 4, 1, 2, true),
                N("c9-9", 81, 7, 4, 21, 23, 21, 28, 2, 1, 2, 4, 4, 2, 2, true),

                // ErNa-009, branching routes: one source feeds several fountains (T and crosses as dividers), longer routes, more taps.
                //  id       lvl cols col sinks  per    min      path   split dec locked  bridges need
                B("c10-1",  82, 6, 1, 3, 3, 3, 3, 15, 17, 18, 26, 0, 1, 1, 0, 0, 0, 0, false),
                B("c10-2",  83, 6, 1, 3, 3, 3, 3, 16, 18, 19, 27, 1, 1, 1, 0, 0, 0, 0, false),
                B("c10-3",  84, 6, 1, 3, 4, 3, 4, 17, 18, 20, 28, 0, 1, 1, 0, 0, 0, 0, false),
                B("c10-4",  85, 7, 1, 3, 3, 3, 3, 18, 20, 21, 30, 1, 1, 1, 0, 0, 0, 0, false),
                B("c10-5",  86, 7, 1, 4, 4, 4, 4, 19, 21, 22, 31, 0, 1, 1, 0, 0, 0, 0, false),
                B("c10-6",  87, 7, 1, 4, 4, 4, 4, 20, 22, 23, 32, 1, 1, 1, 0, 0, 0, 0, false),
                B("c10-7",  88, 7, 1, 4, 4, 4, 4, 21, 23, 24, 33, 1, 2, 1, 0, 0, 0, 0, false),
                B("c10-8",  89, 7, 1, 4, 4, 4, 4, 22, 24, 25, 34, 1, 2, 2, 0, 0, 0, 0, false),
                B("c10-9",  90, 7, 1, 4, 4, 4, 4, 24, 26, 26, 36, 1, 2, 2, 0, 0, 0, 0, false),

                B("c11-1",  91, 6, 2, 4, 4, 2, 2, 18, 20, 18, 26, 0, 0, 1, 0, 0, 0, 1, false),
                B("c11-2",  92, 6, 2, 4, 5, 2, 3, 19, 21, 19, 27, 0, 1, 1, 0, 0, 1, 1, false),
                B("c11-3",  93, 7, 2, 4, 5, 2, 3, 20, 21, 20, 29, 0, 1, 1, 0, 0, 1, 1, true),
                B("c11-4",  94, 7, 2, 5, 5, 2, 3, 21, 23, 21, 30, 0, 1, 1, 0, 0, 1, 2, false),
                B("c11-5",  95, 7, 2, 5, 5, 2, 3, 22, 24, 22, 31, 0, 1, 1, 0, 0, 1, 2, true),
                B("c11-6",  96, 7, 2, 5, 6, 2, 3, 23, 25, 23, 32, 0, 1, 1, 0, 0, 1, 2, true),
                B("c11-7",  97, 7, 2, 5, 6, 2, 3, 24, 26, 24, 33, 0, 1, 2, 0, 0, 1, 2, true),
                B("c11-8",  98, 7, 2, 6, 6, 3, 3, 25, 27, 25, 34, 0, 1, 2, 0, 0, 1, 2, true),
                B("c11-9",  99, 7, 2, 6, 6, 3, 3, 26, 28, 26, 36, 0, 1, 2, 0, 0, 1, 2, true),

                B("c12-1", 100, 6, 3, 4, 4, 1, 2, 20, 22, 18, 26, 0, 0, 1, 2, 3, 0, 1, false),
                B("c12-2", 101, 7, 3, 4, 5, 1, 2, 21, 23, 19, 28, 0, 0, 1, 2, 3, 0, 1, false),
                B("c12-3", 102, 7, 3, 4, 5, 1, 2, 22, 24, 20, 29, 0, 1, 1, 3, 4, 0, 1, false),
                B("c12-4", 103, 7, 3, 5, 5, 1, 3, 23, 25, 21, 30, 0, 1, 1, 3, 4, 0, 1, false),
                B("c12-5", 104, 7, 3, 5, 5, 1, 3, 24, 26, 22, 31, 0, 1, 1, 3, 5, 0, 1, false),
                B("c12-6", 105, 7, 3, 5, 6, 1, 3, 25, 27, 23, 32, 0, 1, 1, 4, 5, 0, 1, false),
                B("c12-7", 106, 7, 3, 5, 6, 1, 3, 26, 28, 24, 33, 0, 1, 1, 4, 5, 0, 1, false),
                B("c12-8", 107, 7, 3, 6, 6, 1, 3, 28, 30, 25, 35, 0, 1, 1, 4, 6, 0, 1, false),
                B("c12-9", 108, 7, 3, 6, 6, 1, 3, 30, 32, 26, 37, 0, 1, 1, 5, 6, 0, 1, false),

                B("c13-1", 109, 7, 4, 5, 5, 1, 2, 22, 24, 19, 28, 0, 0, 1, 2, 3, 0, 1, false),
                B("c13-2", 110, 7, 4, 5, 5, 1, 2, 23, 25, 20, 29, 0, 1, 1, 2, 3, 0, 1, false),
                B("c13-3", 111, 7, 4, 5, 6, 1, 2, 24, 25, 21, 30, 0, 1, 1, 3, 4, 1, 1, false),
                B("c13-4", 112, 7, 4, 5, 6, 1, 2, 25, 27, 22, 31, 0, 1, 1, 3, 4, 1, 1, false),
                B("c13-5", 113, 7, 4, 6, 6, 1, 3, 26, 27, 23, 32, 0, 1, 1, 3, 4, 1, 2, false),
                B("c13-6", 114, 7, 4, 6, 6, 1, 3, 27, 29, 24, 33, 0, 1, 1, 3, 5, 1, 2, false),
                B("c13-7", 115, 7, 4, 6, 7, 1, 3, 29, 31, 25, 35, 0, 1, 2, 4, 5, 1, 2, false),
                B("c13-8", 116, 7, 4, 6, 7, 1, 3, 30, 33, 26, 36, 0, 1, 2, 4, 5, 1, 2, false),
                B("c13-9", 117, 7, 4, 7, 7, 1, 3, 32, 35, 27, 38, 0, 1, 2, 4, 6, 1, 2, false),

                // ErNa-018, chapters 14-18 (levels 118-162) generated again, much longer: no saw-tooth any more (each chapter starts at
                // least where the one before ends: 36 -> 45 -> 54 -> 62 -> 70 -> 79), taller grids (7 columns keep cells of at least
                // ~44 dp on a 360 dp screen; the board scrolls when the rows do not fit), branching routes everywhere, and three checks
                // so a level is not solved at a glance: most route pieces start wrong, many need 2 or 3 taps, several real choices.
                // 14: many locked pieces that force the routes; 15: bridges needed with 3-4 colors; 16: one source feeding 5-7 fountains;
                // 17: many decoy T and crosses next to the routes; 18: four colors with two fountains each, with everything.
                //  id      lvl col row col sinks  per   min      split  decoys  locked  bridges need   wrong multi choices
                H("c14-1", 118, 7,  9, 3, 4, 5, 1, 2, 36, 37, 0, 1, 1, 2,  8, 10, 0, 1, false, 80, 35,  4),
                H("c14-2", 119, 7,  9, 3, 4, 5, 1, 2, 37, 38, 0, 1, 1, 2,  8, 10, 0, 1, false, 80, 35,  4),
                H("c14-3", 120, 7,  9, 3, 4, 5, 1, 2, 38, 39, 0, 1, 1, 2,  8, 10, 0, 1, false, 80, 35,  4),
                H("c14-4", 121, 7,  9, 3, 4, 5, 1, 2, 39, 40, 0, 1, 1, 2,  8, 10, 0, 1, false, 80, 35,  4),
                H("c14-5", 122, 7,  9, 3, 5, 6, 1, 2, 40, 41, 0, 1, 1, 2,  9, 12, 0, 1, false, 80, 35,  4),
                H("c14-6", 123, 7,  9, 3, 5, 6, 1, 2, 41, 42, 0, 1, 1, 2,  9, 12, 0, 1, false, 80, 35,  5),
                H("c14-7", 124, 7,  9, 3, 5, 6, 1, 2, 42, 43, 0, 1, 1, 2,  9, 12, 0, 1, false, 80, 35,  5),
                H("c14-8", 125, 7,  9, 3, 5, 6, 1, 2, 43, 44, 0, 1, 1, 2,  9, 12, 0, 1, false, 80, 35,  5),
                H("c14-9", 126, 7,  9, 3, 5, 6, 1, 2, 44, 45, 0, 1, 1, 2,  9, 12, 0, 1, false, 80, 35,  5),

                H("c15-1", 127, 7, 10, 3, 4, 5, 1, 2, 45, 46, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  5),
                H("c15-2", 128, 7, 10, 3, 4, 5, 1, 2, 46, 47, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  5),
                H("c15-3", 129, 7, 10, 3, 4, 5, 1, 2, 47, 48, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  5),
                H("c15-4", 130, 7, 10, 3, 4, 5, 1, 2, 48, 49, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  5),
                H("c15-5", 131, 7, 10, 4, 5, 6, 1, 2, 49, 50, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  5),
                H("c15-6", 132, 7, 10, 4, 5, 6, 1, 2, 50, 51, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  6),
                H("c15-7", 133, 7, 10, 4, 5, 6, 1, 2, 51, 52, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  6),
                H("c15-8", 134, 7, 10, 4, 5, 6, 1, 2, 52, 53, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  6),
                H("c15-9", 135, 7, 10, 4, 5, 6, 1, 2, 53, 54, 0, 1, 1, 2,  0,  2, 2, 3, true, 80, 35,  6),

                H("c16-1", 136, 7, 11, 1, 6, 6, 6, 6, 54, 55, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-2", 137, 7, 11, 1, 6, 6, 6, 6, 55, 56, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-3", 138, 7, 11, 1, 6, 6, 6, 6, 56, 57, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-4", 139, 7, 11, 1, 6, 6, 6, 6, 57, 58, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-5", 140, 7, 11, 1, 7, 7, 7, 7, 58, 59, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-6", 141, 7, 11, 1, 7, 7, 7, 7, 58, 59, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-7", 142, 7, 11, 1, 7, 7, 7, 7, 59, 60, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-8", 143, 7, 11, 1, 7, 7, 7, 7, 60, 61, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),
                H("c16-9", 144, 7, 11, 1, 7, 7, 7, 7, 61, 62, 1, 3, 1, 3,  0,  2, 0, 0, false, 80, 35,  6),

                H("c17-1", 145, 7, 11, 3, 6, 7, 2, 3, 62, 63, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-2", 146, 7, 11, 3, 6, 7, 2, 3, 63, 64, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-3", 147, 7, 11, 3, 6, 7, 2, 3, 64, 65, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-4", 148, 7, 11, 3, 6, 7, 2, 3, 65, 66, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-5", 149, 7, 11, 3, 6, 7, 2, 3, 66, 67, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-6", 150, 7, 11, 3, 6, 7, 2, 3, 66, 67, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-7", 151, 7, 11, 3, 6, 7, 2, 3, 67, 68, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-8", 152, 7, 11, 3, 6, 7, 2, 3, 68, 69, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),
                H("c17-9", 153, 7, 11, 3, 6, 7, 2, 3, 69, 70, 0, 1, 6, 8,  1,  3, 0, 1, false, 80, 40,  7),

                H("c18-1", 154, 7, 12, 4, 8, 8, 2, 2, 70, 71, 0, 1, 2, 4,  2,  4, 1, 2, false, 85, 40,  8),
                H("c18-2", 155, 7, 12, 4, 8, 8, 2, 2, 71, 72, 0, 1, 2, 4,  2,  4, 1, 2, false, 85, 40,  8),
                H("c18-3", 156, 7, 12, 4, 8, 8, 2, 2, 72, 73, 0, 1, 2, 4,  2,  4, 1, 2, false, 85, 40,  8),
                H("c18-4", 157, 7, 12, 4, 8, 8, 2, 2, 73, 74, 0, 1, 2, 4,  2,  4, 1, 2, false, 85, 40,  8),
                H("c18-5", 158, 7, 12, 4, 8, 8, 2, 2, 74, 75, 0, 1, 2, 4,  3,  5, 1, 2, false, 85, 40,  8),
                H("c18-6", 159, 7, 12, 4, 8, 8, 2, 2, 75, 76, 0, 1, 2, 4,  3,  5, 1, 2, false, 85, 40,  9),
                H("c18-7", 160, 7, 12, 4, 8, 8, 2, 2, 76, 77, 0, 1, 2, 4,  3,  5, 1, 2, false, 85, 40,  9),
                H("c18-8", 161, 7, 12, 4, 8, 8, 2, 2, 77, 78, 0, 1, 2, 4,  3,  5, 1, 2, false, 85, 40,  9),
                H("c18-9", 162, 7, 12, 4, 8, 8, 2, 2, 78, 79, 0, 1, 2, 4,  3,  5, 1, 2, false, 85, 40,  9),
            },
        };

        /// <summary>
        /// A tier of chapters 10-13 (ErNa-009): <paramref name="colors"/> sources, each feeding <paramref name="perLo"/>..<paramref name="perHi"/>
        /// fountains (<paramref name="sinkLo"/>..<paramref name="sinkHi"/> in all) through T and crosses; crosses used as dividers; decoys;
        /// locked pieces; bridges.
        /// </summary>
        static DifficultyTier B(string id, int level, int cols, int colors, int sinkLo, int sinkHi, int perLo, int perHi, int minLo, int minHi,
            int pathLo, int pathHi, int splitLo, int splitHi, int decoys, int lockLo, int lockHi, int bridgeLo, int bridgeHi, bool needBridge) =>
            DifficultyTable.Tier(id, level, level, R(Cols, cols, cols), R(Rows, RowsFor(cols), RowsFor(cols)), R(MinMoves, minLo, minHi), R(Path, pathLo, pathHi),
                R(Sinks, sinkLo, sinkHi), R(Colors, colors, colors), R(SinksPerColor, perLo, perHi), R(CrossSplits, splitLo, splitHi), R(Decoys, 0, decoys),
                R(Locked, lockLo, lockHi), R(Bridges, bridgeLo, bridgeHi), R(NeedBridge, needBridge ? 1 : 0, needBridge ? 1 : 0));

        /// <summary>ErNa-017: a branching tier like <see cref="B"/> with a minimum number of decoys off the routes too.</summary>
        static DifficultyTier D(string id, int level, int cols, int colors, int sinkLo, int sinkHi, int perLo, int perHi, int minLo, int minHi,
            int pathLo, int pathHi, int splitLo, int splitHi, int decoyLo, int decoyHi, int lockLo, int lockHi, int bridgeLo, int bridgeHi, bool needBridge) =>
            DifficultyTable.Tier(id, level, level, R(Cols, cols, cols), R(Rows, RowsFor(cols), RowsFor(cols)), R(MinMoves, minLo, minHi), R(Path, pathLo, pathHi),
                R(Sinks, sinkLo, sinkHi), R(Colors, colors, colors), R(SinksPerColor, perLo, perHi), R(CrossSplits, splitLo, splitHi), R(Decoys, decoyLo, decoyHi),
                R(Locked, lockLo, lockHi), R(Bridges, bridgeLo, bridgeHi), R(NeedBridge, needBridge ? 1 : 0, needBridge ? 1 : 0));

        /// <summary>
        /// ErNa-018: a branching tier like <see cref="D"/> with its own rows (taller grids) and the three hardness checks: least percent of
        /// wrong route pieces, of route pieces needing 2-3 taps, and least choices along the solution. The route length is left to the
        /// minimum moves (any length that fits the grid).
        /// </summary>
        static DifficultyTier H(string id, int level, int cols, int rows, int colors, int sinkLo, int sinkHi, int perLo, int perHi, int minLo, int minHi,
            int splitLo, int splitHi, int decoyLo, int decoyHi, int lockLo, int lockHi, int bridgeLo, int bridgeHi, bool needBridge, int wrong, int multiTap, int choices) =>
            DifficultyTable.Tier(id, level, level, R(Cols, cols, cols), R(Rows, rows, rows), R(MinMoves, minLo, minHi), R(Path, sinkHi, cols * rows - colors - sinkHi),
                R(Sinks, sinkLo, sinkHi), R(Colors, colors, colors), R(SinksPerColor, perLo, perHi), R(CrossSplits, splitLo, splitHi), R(Decoys, decoyLo, decoyHi),
                R(Locked, lockLo, lockHi), R(Bridges, bridgeLo, bridgeHi), R(NeedBridge, needBridge ? 1 : 0, needBridge ? 1 : 0),
                R(Wrong, wrong, 100), R(MultiTap, multiTap, 100), R(Choices, choices, 999));

        /// <summary>A Challenge step (ErNa-007): levels <paramref name="first"/>..<paramref name="last"/> of a run.</summary>
        static DifficultyTier S(string id, int first, int last, int cols, int colors, int sinks, int minLo, int minHi, int pathLo, int pathHi, int tees,
            int crosses, int lockLo, int lockHi, int bridgeLo, int bridgeHi, bool needBridge) =>
            DifficultyTable.Tier(id, first, last, R(Cols, cols, cols), R(Rows, RowsFor(cols), RowsFor(cols)), R(MinMoves, minLo, minHi), R(Path, pathLo, pathHi),
                R(Tees, sinks == 2 && colors == 1 ? 1 : 0, Math.Max(tees, sinks == 2 && colors == 1 ? 1 : 0)), R(Crosses, 0, crosses), R(Sinks, sinks, sinks),
                R(Colors, colors, colors), R(Locked, lockLo, lockHi), R(Bridges, bridgeLo, bridgeHi), R(NeedBridge, needBridge ? 1 : 0, needBridge ? 1 : 0));

        /// <summary>
        /// ErNa-021: default Challenge table (copied into PlumberConfig.asset; the asset is the one that counts). The curve of ErNa-007
        /// moved up: the first level already asks 8-10 moves (5x7), and the least minimum of a step never goes down from one step to the
        /// next (a novelty no longer makes the minimum drop). One step every 3 levels at the start, every 5 later; up to 7x9 with 4 colors.
        /// After the last step the run stays on it.
        /// </summary>
        public static DifficultyTable Challenge() => new DifficultyTable
        {
            tiers =
            {
                //  id      levels  cols col snk  min      path    tee cr  locked  bridges need
                S("ch-1",   1,  3, 5, 1, 1,  8, 10,  9, 15, 0, 0, 0, 0, 0, 0, false),
                S("ch-2",   4,  6, 5, 1, 2,  8, 11,  9, 14, 1, 0, 0, 0, 0, 0, false),
                S("ch-3",   7,  9, 5, 2, 2,  9, 11,  9, 14, 0, 0, 0, 0, 0, 0, false),
                S("ch-4",  10, 12, 6, 1, 2,  9, 12, 10, 16, 1, 0, 0, 0, 0, 0, false),
                S("ch-5",  13, 15, 6, 2, 2, 10, 12, 10, 16, 1, 0, 0, 0, 0, 0, false),
                S("ch-6",  16, 20, 6, 2, 2, 10, 13, 11, 17, 1, 1, 0, 0, 0, 0, false),
                S("ch-7",  21, 25, 6, 2, 2, 10, 13, 11, 17, 1, 0, 0, 0, 1, 1, true),
                S("ch-8",  26, 30, 6, 2, 2, 11, 14, 12, 18, 1, 0, 2, 4, 0, 1, false),
                S("ch-9",  31, 35, 6, 3, 3, 11, 14, 12, 18, 1, 0, 0, 0, 0, 0, false),
                S("ch-10", 36, 40, 6, 3, 3, 12, 15, 13, 19, 1, 1, 2, 3, 0, 1, false),
                S("ch-11", 41, 45, 6, 3, 3, 12, 15, 13, 19, 1, 1, 0, 0, 1, 1, true),
                S("ch-12", 46, 50, 6, 4, 4, 13, 16, 14, 20, 1, 0, 0, 0, 0, 1, false),
                S("ch-13", 51, 55, 7, 3, 3, 14, 17, 15, 22, 2, 1, 2, 3, 1, 1, true),
                S("ch-14", 56, 60, 7, 4, 4, 15, 18, 16, 23, 2, 1, 0, 0, 0, 1, false),
                S("ch-15", 61, 65, 7, 4, 4, 16, 19, 17, 24, 2, 1, 2, 3, 1, 2, true),
                S("ch-16", 66, 70, 7, 4, 4, 18, 22, 19, 27, 2, 1, 3, 4, 1, 2, true),
            },
        };

        /// <summary>
        /// ErNa-021: the steps of the daily challenge = the Challenge table of ErNa-007 (one step every 3 levels at the start, every 5
        /// later; from 3x4 with one source to 7x9 with 4; saw-tooth). Unchanged, so the daily levels stay the same; the daily uses only
        /// the steps named in <c>ChallengeSettings.dailyTiers</c>, and the margin of each from its index in this table.
        /// </summary>
        public static DifficultyTable Daily() => new DifficultyTable
        {
            tiers =
            {
                //  id     levels  cols col snk  min      path    tee cr  locked  bridges need
                S("ch-1",  1,  3, 3, 1, 1,  1,  3,  1,  4, 0, 0, 0, 0, 0, 0, false),
                S("ch-2",  4,  6, 4, 1, 1,  3,  5,  4,  7, 0, 0, 0, 0, 0, 0, false),
                S("ch-3",  7,  9, 4, 1, 2,  2,  4,  3,  6, 1, 0, 0, 0, 0, 0, false),
                S("ch-4", 10, 12, 5, 1, 2,  5,  8,  6, 11, 1, 0, 0, 0, 0, 0, false),
                S("ch-5", 13, 15, 5, 2, 2,  3,  6,  4,  9, 0, 0, 0, 0, 0, 0, false),
                S("ch-6", 16, 20, 5, 2, 2,  6,  9,  7, 12, 1, 0, 0, 0, 0, 0, false),
                S("ch-7", 21, 25, 6, 2, 2,  8, 11,  9, 15, 1, 1, 0, 0, 0, 0, false),
                S("ch-8", 26, 30, 5, 2, 2,  5,  8,  6, 11, 1, 0, 0, 0, 1, 1, true),
                S("ch-9", 31, 35, 6, 2, 2,  9, 12, 10, 16, 1, 1, 0, 0, 1, 2, true),
                S("ch-10", 36, 40, 6, 2, 2,  8, 11,  9, 15, 1, 0, 2, 4, 0, 1, false),
                S("ch-11", 41, 45, 6, 3, 3,  7, 10,  8, 14, 1, 0, 0, 0, 0, 0, false),
                S("ch-12", 46, 50, 6, 3, 3, 10, 13, 11, 17, 1, 1, 2, 3, 0, 1, false),
                S("ch-13", 51, 55, 7, 3, 3, 12, 15, 13, 20, 2, 1, 2, 3, 1, 1, true),
                S("ch-14", 56, 60, 6, 4, 4,  8, 11,  9, 15, 1, 0, 0, 0, 0, 1, false),
                S("ch-15", 61, 65, 7, 4, 4, 12, 16, 14, 21, 2, 1, 2, 3, 1, 2, true),
                S("ch-16", 66, 70, 7, 4, 4, 15, 20, 17, 25, 2, 1, 3, 4, 1, 2, true),
            },
        };

        /// <summary>The values of a level that are outside its tier (empty list = OK).</summary>
        public static List<string> CheckTier(DifficultyTier tier, PipeGrid grid, int minMoves, int pathLength)
        {
            var problems = new List<string>();
            void Check(string key, int value)
            {
                if (tier.TryGet(key, out var r) && !r.Contains(value)) problems.Add($"{key} {value} outside {r.min}..{r.max}");
            }
            Check(Cols, grid.Width);
            Check(Rows, grid.Height);
            Check(MinMoves, minMoves);
            Check(Path, pathLength);
            Check(Tees, grid.Count(PieceKind.Tee));
            Check(Crosses, grid.Count(PieceKind.Cross));
            Check(Sinks, grid.Count(PieceKind.Sink));
            Check(Colors, grid.ColorCount());
            Check(Locked, grid.CountLocked());
            Check(Bridges, grid.Count(PieceKind.Bridge));
            if (tier.TryGet(SinksPerColor, out var per))
            {
                // every color has its fountains in range, and at least one source feeds 2 or more (ErNa-009)
                int colors = grid.ColorCount(), most = 0;
                for (int color = 0; color < colors; color++)
                {
                    int n = grid.CountSinks(color);
                    most = Math.Max(most, n);
                    if (!per.Contains(n)) problems.Add($"{SinksPerColor} {n} (color {color}) outside {per.min}..{per.max}");
                }
                if (most < 2) problems.Add("no source feeds 2 or more fountains");
            }
            return problems;
        }
    }
}
