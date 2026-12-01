using System;
using System.Collections.Generic;

namespace ResolverMaster.Core.Puzzle
{
    /// <summary>
    /// TJ-003: gives a color to every piece of a level so that pieces that touch get different (and, when possible, not similar) colors
    /// and the colors are used evenly, from the level seed: the same level always gets the same colors. Pure logic, any game (cars,
    /// tiles, pieces). Colors are indices 0..colors-1; pieces with a fixed color (<c>preset</c> >= 0, e.g. reserved target cars) are
    /// not changed and their color may be outside that range (only <c>similar</c> is asked about it).
    /// Greedy and deterministic: the pieces with more neighbours first (ties: seeded order); for each one, the color with the fewest
    /// neighbours of the same color, then of a similar color, then the least used so far, then the seeded order of the colors.
    /// </summary>
    public static class ColorAssignment
    {
        const int SameCost = 1000, SimilarCost = 100;

        /// <param name="neighbours">For each piece, the pieces it touches (symmetric).</param>
        /// <param name="colors">How many colors can be chosen.</param>
        /// <param name="seed">The level seed.</param>
        /// <param name="group">Separates independent choices of one level.</param>
        /// <param name="similar">Two colors too alike to sit side by side (null: none).</param>
        /// <param name="preset">Fixed colors (-1 = to choose), or null.</param>
        public static int[] Assign(IReadOnlyList<IReadOnlyList<int>> neighbours, int colors, int seed, int group = 0,
            Func<int, int, bool> similar = null, IReadOnlyList<int> preset = null)
        {
            if (neighbours == null) throw new ArgumentNullException(nameof(neighbours));
            if (colors <= 0) throw new ArgumentOutOfRangeException(nameof(colors));
            int n = neighbours.Count;
            var result = new int[n];
            var rng = new SeededRandom(unchecked((ulong)(uint)seed), 0xC0105u + (ulong)(uint)group);
            var tie = new int[n];
            for (int i = 0; i < n; i++) tie[i] = i;
            rng.Shuffle(tie);
            var rank = new int[n];
            for (int i = 0; i < n; i++) rank[tie[i]] = i;
            var order = new List<int>();
            for (int i = 0; i < n; i++)
            {
                result[i] = preset != null && i < preset.Count ? preset[i] : -1;
                if (result[i] < 0) order.Add(i);
            }
            order.Sort((a, b) =>
            {
                int d = neighbours[b].Count.CompareTo(neighbours[a].Count);
                return d != 0 ? d : rank[a].CompareTo(rank[b]);
            });
            var palette = new int[colors];
            for (int c = 0; c < colors; c++) palette[c] = c;
            rng.Shuffle(palette);
            var used = new int[colors];
            foreach (int piece in order)
            {
                int best = palette[0];
                long bestCost = long.MaxValue;
                foreach (int c in palette)
                {
                    long cost = used[c];
                    foreach (int other in neighbours[piece])
                    {
                        int oc = result[other];
                        if (oc < 0) continue;
                        if (oc == c) cost += SameCost;
                        else if (similar != null && similar(c, oc)) cost += SimilarCost;
                    }
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = c;
                    }
                }
                result[piece] = best;
                used[best]++;
            }
            return result;
        }
    }
}
