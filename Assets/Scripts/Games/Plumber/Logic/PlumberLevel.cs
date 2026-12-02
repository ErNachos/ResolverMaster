using System;
using System.Collections.Generic;

namespace ResolverMaster.Games.Plumber
{
    /// <summary>
    /// A saved plumber level (Story levels are generated once in the Editor and shipped as data, never regenerated on the phone).
    /// <see cref="cells"/> uses the <see cref="PlumberLevelCodec"/> text form.
    /// </summary>
    [Serializable]
    public sealed class PlumberLevel
    {
        /// <summary>1-based position in the Story (levels are numbered across chapters: 1..27).</summary>
        public int number;
        /// <summary>1-based chapter.</summary>
        public int chapter;
        /// <summary>0-based position inside the chapter. (game, chapter, index) is the stable id used by the save.</summary>
        public int index;
        /// <summary>Difficulty tier id it was generated in.</summary>
        public string tier;
        public int seed;
        public int width;
        public int height;
        /// <summary>Minimum taps, computed by <see cref="PlumberSolver"/> (checked again by the validator).</summary>
        public int minMoves;
        /// <summary>Pipe cells the water crosses in the optimal solution.</summary>
        public int path;
        public string cells;

        public PipeGrid CreateGrid() => PlumberLevelCodec.Parse(cells);
    }

    /// <summary>The JSON file of the Story levels: Assets/Resources/Games/Plumber/plumber_story.json.</summary>
    [Serializable]
    public sealed class PlumberLevelSet
    {
        public List<PlumberLevel> levels = new List<PlumberLevel>();

        /// <summary>ErNa-017: the levels already played (chapters 1-13) never change: their number, place, grid and minimum.</summary>
        public const int FrozenLevels = 117;

        /// <summary>ErNa-018: minimum moves of the last Story level (level 162).</summary>
        public static readonly (int min, int max) FinalMinMoves = (76, 80);

        /// <summary>ErNa-017: SHA-256 of the first <see cref="FrozenLevels"/> levels as saved before chapters 14-18 were added.</summary>
        public const string FrozenFingerprint = "63a577875caa5badf605a7eab48f872d84439e16d767f6068ccf44bac82c9cb9";

        /// <summary>SHA-256 (hex) of number, chapter, index, cells and minimum of the first <paramref name="count"/> levels.</summary>
        public static string Fingerprint(IReadOnlyList<PlumberLevel> levels, int count)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Math.Min(count, levels.Count); i++)
            {
                var l = levels[i];
                sb.Append(l.number).Append(':').Append(l.chapter).Append(':').Append(l.index).Append(':').Append(l.cells).Append(':').Append(l.minMoves).Append(';');
            }
            using var sha = System.Security.Cryptography.SHA256.Create();
            var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString()));
            var hex = new System.Text.StringBuilder(64);
            foreach (byte b in hash) hex.Append(b.ToString("x2"));
            return hex.ToString();
        }
    }
}
