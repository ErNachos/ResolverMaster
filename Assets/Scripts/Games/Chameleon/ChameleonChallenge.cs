using System;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Puzzle;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// The Cami Challenge: only its step table and margins (ChameleonConfig) and its generator with the exact solver; everything else is
    /// Core. Pure and thread-safe. The level data is the grid, then ';' and one shortest way (for nothing but tests and previews).
    /// </summary>
    public sealed class ChameleonChallenge : IChallengeSource
    {
        readonly int _maxAttempts, _maxStates;

        public DifficultyTable Table { get; }
        public DifficultyTable DailyTable => Table;
        public ChallengeSettings Settings { get; }

        public ChameleonChallenge(DifficultyTable table, ChallengeSettings settings, int maxAttempts, int maxStates)
        {
            Table = table ?? throw new ArgumentNullException(nameof(table));
            Settings = settings ?? new ChallengeSettings();
            _maxAttempts = Math.Max(1, maxAttempts);
            _maxStates = Math.Max(1000, maxStates);
        }

        public bool TryGenerate(DifficultyTier tier, int seed, out string levelData, out int minMoves)
        {
            try
            {
                var r = ChameleonGenerator.Generate(ChameleonGenerator.Settings.FromTier(tier, _maxAttempts, _maxStates), seed);
                levelData = r.Layout + ";" + ChameleonLevel.Encode(r.Solution);
                minMoves = r.MinMoves;
                return true;
            }
            catch (InvalidOperationException)
            {
                levelData = null;
                minMoves = 0;
                return false;
            }
        }

        /// <summary>A playable level from a generated Challenge level.</summary>
        public static ChameleonLevel ToLevel(int number, string tier, int seed, string data, int minMoves)
        {
            var parts = data.Split(';');
            var layout = ChameleonLayout.Parse(parts[0]);
            return new ChameleonLevel
            {
                number = number, chapter = 0, index = number - 1, tier = tier, seed = seed,
                width = layout.Width, height = layout.Height, minMoves = minMoves, cells = parts[0],
                solution = parts.Length > 1 ? parts[1] : "",
            };
        }
    }
}
