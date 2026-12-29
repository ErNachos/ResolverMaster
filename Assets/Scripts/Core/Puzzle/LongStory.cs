using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ResolverMaster.Core.Puzzle
{
    /// <summary>
    /// CM-002: Traffic jam, Pino and Cami went from 7 to 10 chapters. The levels already published never change (checked through
    /// <see cref="Fingerprint"/>); the new ones have their own, stricter rules.
    /// </summary>
    public static class LongStory
    {
        /// <summary>Levels of Traffic jam, Pino and Cami published before CM-002.</summary>
        public const int PublishedLevels = 63;
        /// <summary>Further fixed seeds tried (seed + 1000 k) for a long level: its rules are strict.</summary>
        public const int SeedRetries = 199;

        /// <summary>A level of the chapters added later (generated with the long settings).</summary>
        public static bool IsLong(int number) => number > PublishedLevels;

        /// <summary>
        /// Difficulty between two chapters: the published chapters restart a little easier (saw tooth), the added ones start at least
        /// where the previous chapter ends.
        /// </summary>
        public static bool ChapterStartOk(int number, int previousMoves, int moves) =>
            IsLong(number) ? moves >= previousMoves : moves < previousMoves;

        /// <summary>Two new levels sharing this much of their pieces are too alike.</summary>
        public const float TooSimilar = 0.6f;

        /// <summary>SHA-256 (hex) of the given lines, one per level.</summary>
        public static string Fingerprint(IEnumerable<string> lines)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", lines)));
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        /// <summary>The line of a level in <see cref="Fingerprint"/>.</summary>
        public static string Line(int number, int chapter, int index, int minMoves, string cells) =>
            number + ";" + chapter + ";" + index + ";" + minMoves + ";" + cells;

        /// <summary>Levels written as a list of pieces (Traffic jam): pieces in common over all pieces.</summary>
        public static float SharedTokens(string a, string b)
        {
            var x = new HashSet<string>(a.Split(' '));
            var y = new HashSet<string>(b.Split(' '));
            int common = 0;
            foreach (var t in x)
                if (y.Contains(t)) common++;
            return common / (float)(x.Count + y.Count - common);
        }

        /// <summary>Levels written as a grid of characters: cells alike over cells used; <paramref name="empty"/> is a free cell.</summary>
        public static float SharedCells(string a, string b, char empty = '\0')
        {
            if (a.Length != b.Length) return 0f;
            int used = 0, same = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == '/' || (a[i] == empty && b[i] == empty)) continue;
                used++;
                if (a[i] == b[i]) same++;
            }
            return used == 0 ? 0f : same / (float)used;
        }
    }
}
