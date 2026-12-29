using System;
using System.Collections.Generic;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>A set of regions (at most 128).</summary>
    public readonly struct RegionSet : IEquatable<RegionSet>
    {
        public readonly ulong Lo, Hi;

        public RegionSet(ulong lo, ulong hi) { Lo = lo; Hi = hi; }

        public static RegionSet Single(int i) => i < 64 ? new RegionSet(1UL << i, 0) : new RegionSet(0, 1UL << (i - 64));
        public bool Has(int i) => i < 64 ? (Lo & (1UL << i)) != 0 : (Hi & (1UL << (i - 64))) != 0;
        public bool IsEmpty => (Lo | Hi) == 0;
        public bool Intersects(RegionSet o) => ((Lo & o.Lo) | (Hi & o.Hi)) != 0;
        public static RegionSet operator |(RegionSet a, RegionSet b) => new RegionSet(a.Lo | b.Lo, a.Hi | b.Hi);
        public static RegionSet operator &(RegionSet a, RegionSet b) => new RegionSet(a.Lo & b.Lo, a.Hi & b.Hi);
        public RegionSet Without(RegionSet o) => new RegionSet(Lo & ~o.Lo, Hi & ~o.Hi);
        public bool Equals(RegionSet o) => Lo == o.Lo && Hi == o.Hi;
        public override bool Equals(object obj) => obj is RegionSet o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                ulong h = (Lo ^ (Hi * 0x9E3779B97F4A7C15UL)) * 0xBF58476D1CE4E5B9UL;
                return (int)(h ^ (h >> 31));
            }
        }
    }

    /// <summary>
    /// A level as a graph: each connected group of squares of one color is a region. Cami's zone is always a set of whole regions of
    /// the start grid, so that set is the whole state of a game (the color of the zone does not matter for what can still be done).
    /// </summary>
    public sealed class ChameleonGraph
    {
        public readonly ChameleonLayout Layout;
        /// <summary>Region of each cell (-1 for a stone). Region 0 is the one of Cami's start cell.</summary>
        public readonly int[] RegionOf;
        public readonly int[] Color;
        public readonly int[] Size;
        readonly RegionSet[] _adjacent;
        readonly RegionSet[] _byColor = new RegionSet[ChameleonLayout.PaletteSize];

        public int Count => Color.Length;
        public readonly RegionSet All;
        public readonly RegionSet Start = RegionSet.Single(0);

        public ChameleonGraph(ChameleonLayout layout)
        {
            Layout = layout;
            RegionOf = new int[layout.CellCount];
            for (int i = 0; i < RegionOf.Length; i++) RegionOf[i] = -1;
            var colors = new List<int>();
            var sizes = new List<int>();
            var stack = new Stack<int>();
            for (int c = 0; c < layout.CellCount; c++)
            {
                if (layout.IsStone(c) || RegionOf[c] >= 0) continue;
                int id = colors.Count, size = 0;
                colors.Add(layout.Color(c));
                RegionOf[c] = id;
                stack.Push(c);
                while (stack.Count > 0)
                {
                    int cell = stack.Pop();
                    size++;
                    for (int d = 0; d < 4; d++)
                    {
                        int n = layout.Neighbor(cell, d);
                        if (n < 0 || RegionOf[n] >= 0 || layout.IsStone(n) || layout.Color(n) != colors[id]) continue;
                        RegionOf[n] = id;
                        stack.Push(n);
                    }
                }
                sizes.Add(size);
            }
            Color = colors.ToArray();
            Size = sizes.ToArray();
            _adjacent = new RegionSet[Count];
            for (int c = 0; c < layout.CellCount; c++)
            {
                int r = RegionOf[c];
                if (r < 0) continue;
                for (int d = 0; d < 4; d++)
                {
                    int n = layout.Neighbor(c, d);
                    if (n >= 0 && RegionOf[n] >= 0 && RegionOf[n] != r) _adjacent[r] |= RegionSet.Single(RegionOf[n]);
                }
            }
            for (int r = 0; r < Count; r++)
            {
                All |= RegionSet.Single(r);
                _byColor[Color[r]] |= RegionSet.Single(r);
            }
        }

        public RegionSet OfColor(int color) => _byColor[color];

        /// <summary>The regions touching <paramref name="zone"/> from outside.</summary>
        public RegionSet Border(RegionSet zone) => Adjacent(zone).Without(zone);

        RegionSet Adjacent(RegionSet set)
        {
            ulong lo = 0, hi = 0;
            for (ulong m = set.Lo; m != 0; m &= m - 1)
            {
                var a = _adjacent[Bit(m)];
                lo |= a.Lo;
                hi |= a.Hi;
            }
            for (ulong m = set.Hi; m != 0; m &= m - 1)
            {
                var a = _adjacent[64 + Bit(m)];
                lo |= a.Lo;
                hi |= a.Hi;
            }
            return new RegionSet(lo, hi);
        }

        static readonly int[] s_debruijn = BuildDeBruijn();
        const ulong DeBruijn = 0x03F79D71B4CB0A89UL;

        static int[] BuildDeBruijn()
        {
            var t = new int[64];
            for (int i = 0; i < 64; i++) t[((1UL << i) * DeBruijn) >> 58] = i;
            return t;
        }

        /// <summary>Index of the lowest set bit.</summary>
        static int Bit(ulong m) => s_debruijn[unchecked((m & (~m + 1)) * DeBruijn) >> 58];

        int ColorsIn(RegionSet set)
        {
            int n = 0;
            for (int c = 0; c < _byColor.Length; c++)
                if (_byColor[c].Intersects(set)) n++;
            return n;
        }

        /// <summary>
        /// A lower bound of the moves still needed (never more than the truth, so the solver stays exact). After k moves the zone holds
        /// at most the regions within k steps of it, and every color left beyond them needs one more move: the bound is the largest
        /// k + (colors farther than k steps). It drops by at most 1 with one move.
        /// </summary>
        public int Bound(RegionSet zone)
        {
            var rest = All.Without(zone);
            int best = ColorsIn(rest);
            var reached = zone;
            var front = Border(zone);
            for (int k = 1; !front.IsEmpty; k++)
            {
                reached |= front;
                rest = rest.Without(front);
                int v = k + ColorsIn(rest);
                if (v > best) best = v;
                front = Adjacent(front).Without(reached);
            }
            return best;
        }

        public int CellsIn(RegionSet set)
        {
            int n = 0;
            for (int r = 0; r < Count; r++)
                if (set.Has(r)) n += Size[r];
            return n;
        }
    }
}
