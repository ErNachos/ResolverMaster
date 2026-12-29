using ResolverMaster.Core.Puzzle;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// Default difficulty tables of Cami. Story: one tier per level (10 chapters of 9), a saw tooth inside a chapter; no chapter is
    /// easier than the one before (neither its easiest nor its hardest level). Challenge: two or three levels per step, each step with one exact
    /// minimum (so it never goes down), starting at 8 moves; the daily challenge takes its 5 steps from the same table.
    /// </summary>
    public static class ChameleonDifficulty
    {
        public const string Cols = "cols", Rows = "rows", Colors = "colors", Stones = "stones", Walls = "walls", MinMoves = "minMoves";

        static readonly int[][] s_moves =
        {
            new[] { 3, 4, 4, 5, 5, 6, 5, 6, 7 },
            new[] { 6, 6, 7, 7, 8, 9, 8, 9, 10 },
            new[] { 8, 9, 9, 10, 10, 11, 10, 11, 12 },
            new[] { 10, 11, 12, 12, 13, 14, 13, 14, 15 },
            new[] { 13, 14, 15, 15, 16, 17, 16, 17, 18 },
            new[] { 16, 17, 18, 19, 20, 19, 20, 21, 22 },
            new[] { 20, 21, 22, 23, 24, 25, 26, 27, 28 },
            // CM-002: scree (dense scattered stones), gorge (walls), fortress (the thickest walls), up to 35 moves
            new[] { 28, 29, 29, 30, 30, 30, 31, 31, 31 },
            new[] { 31, 31, 32, 32, 32, 32, 33, 33, 33 },
            new[] { 33, 33, 34, 34, 34, 34, 35, 35, 35 },
        };

        public static DifficultyTable Story()
        {
            var table = new DifficultyTable();
            for (int chapter = 0; chapter < s_moves.Length; chapter++)
            for (int i = 0; i < 9; i++)
            {
                int n = chapter * 9 + i + 1, cols, rows, colors, stones = 0, walls = 0;
                switch (chapter)
                {
                    case 0: cols = 5; rows = 6; colors = 3; break;
                    case 1: cols = i < 4 ? 5 : 6; rows = i < 4 ? 7 : 8; colors = 4; break;
                    case 2: cols = i < 5 ? 6 : 7; rows = i < 5 ? 8 : 9; colors = 4; stones = 4 + i / 2; break;
                    case 3: cols = i < 4 ? 7 : 8; rows = i < 4 ? 9 : 10; colors = 5; break;
                    case 4: cols = 8; rows = 10; colors = 5; stones = 14 + i / 2; walls = 1; break;
                    case 5: cols = 8; rows = 10; colors = 6; stones = 8 + i; walls = i >= 4 ? 1 : 0; break;
                    case 6: cols = 8; rows = 10; colors = 6; stones = 18 + i; walls = 1; break;
                    case 7: cols = 8; rows = 10; colors = 6; stones = 24; break;
                    case 8: cols = 8; rows = 10; colors = 6; stones = 26; walls = 1; break;
                    default: cols = 8; rows = 10; colors = 6; stones = 28; walls = 1; break;
                }
                int moves = s_moves[chapter][i];
                table.tiers.Add(Step("st-" + n, n, n, cols, rows, colors, stones, walls, moves, moves));
            }
            return table;
        }

        public static DifficultyTable Challenge()
        {
            var table = new DifficultyTable();
            void Add(int first, int last, int cols, int rows, int colors, int stones, int walls, int min, int max) =>
                table.tiers.Add(Step("ch-" + (table.tiers.Count + 1), first, last, cols, rows, colors, stones, walls, min, max));
            Add(1, 2, 6, 7, 4, 0, 0, 8, 8);
            Add(3, 4, 7, 8, 4, 0, 0, 9, 9);
            Add(5, 6, 7, 8, 5, 0, 0, 10, 10);
            Add(7, 8, 7, 9, 5, 0, 0, 11, 11);
            Add(9, 10, 7, 9, 5, 6, 0, 12, 12);
            Add(11, 12, 8, 9, 5, 8, 1, 13, 13);
            Add(13, 14, 7, 9, 6, 6, 0, 14, 14);
            Add(15, 16, 8, 9, 6, 8, 0, 15, 15);
            Add(17, 18, 8, 10, 6, 8, 0, 16, 16);
            Add(19, 20, 8, 10, 6, 12, 0, 17, 17);
            Add(21, 23, 8, 10, 6, 14, 1, 18, 18);
            Add(24, 26, 8, 10, 6, 16, 1, 19, 19);
            Add(27, 29, 8, 10, 6, 18, 1, 20, 20);
            Add(30, 32, 8, 10, 6, 20, 1, 21, 21);
            return table;
        }

        static DifficultyTier Step(string id, int first, int last, int cols, int rows, int colors, int stones, int walls, int min, int max) =>
            DifficultyTable.Tier(id, first, last, new DifficultyRange(Cols, cols, cols), new DifficultyRange(Rows, rows, rows),
                new DifficultyRange(Colors, colors, colors), new DifficultyRange(Stones, stones, stones),
                new DifficultyRange(Walls, walls, walls), new DifficultyRange(MinMoves, min, max));
    }
}
