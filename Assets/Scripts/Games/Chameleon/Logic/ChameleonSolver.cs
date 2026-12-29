using System.Collections.Generic;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// Exact minimum moves (A* over the zones, with <see cref="ChameleonGraph.Bound"/>). A move is a color: the zone takes every region
    /// of that color it touches. A move that removes a color completely is always right, so only it is tried then.
    /// </summary>
    public static class ChameleonSolver
    {
        readonly struct Node
        {
            public readonly RegionSet Parent;
            public readonly int Moves, Color;
            public Node(RegionSet parent, int moves, int color) { Parent = parent; Moves = moves; Color = color; }
        }

        /// <summary>
        /// The colors of a shortest way from <paramref name="zone"/> to the whole board, or null when more than
        /// <paramref name="maxStates"/> states would be needed (or the minimum is above <paramref name="maxMoves"/>).
        /// </summary>
        public static List<int> Solve(ChameleonGraph graph, RegionSet zone, int maxStates, int maxMoves = 120)
        {
            if (zone.Equals(graph.All)) return new List<int>();
            var seen = new Dictionary<RegionSet, Node>(1024) { [zone] = new Node(default, 0, -1) };
            var buckets = new List<Stack<(RegionSet, int)>>();
            void Push(int f, RegionSet s, int g)
            {
                while (buckets.Count <= f) buckets.Add(new Stack<(RegionSet, int)>());
                buckets[f].Push((s, g));
            }
            Push(graph.Bound(zone), zone, 0);
            for (int f = 0; f < buckets.Count && f <= maxMoves; f++)
            {
                var bucket = buckets[f];
                while (bucket.Count > 0)
                {
                    var (s, g) = bucket.Pop();
                    if (seen[s].Moves < g) continue;   // reached again with fewer moves
                    var border = graph.Border(s);
                    int only = -1;
                    for (int c = 0; c < ChameleonLayout.PaletteSize; c++)
                    {
                        var left = graph.OfColor(c).Without(s);
                        if (!left.IsEmpty && left.Without(border).IsEmpty)
                        {
                            only = c;
                            break;
                        }
                    }
                    for (int c = 0; c < ChameleonLayout.PaletteSize; c++)
                    {
                        if (only >= 0 && c != only) continue;
                        var add = border & graph.OfColor(c);
                        if (add.IsEmpty) continue;
                        var next = s | add;
                        int moves = g + 1;
                        if (seen.TryGetValue(next, out var old) && old.Moves <= moves) continue;
                        seen[next] = new Node(s, moves, c);
                        if (next.Equals(graph.All))
                        {
                            // the first goal with the smallest f: a shortest way
                            if (moves <= f) return Path(seen, next);
                            Push(moves, next, moves);
                            continue;
                        }
                        Push(moves + graph.Bound(next), next, moves);
                    }
                    if (seen.ContainsKey(graph.All) && seen[graph.All].Moves <= f) return Path(seen, graph.All);
                    if (seen.Count > maxStates) return null;
                }
            }
            return null;
        }

        static List<int> Path(Dictionary<RegionSet, Node> seen, RegionSet end)
        {
            var path = new List<int>();
            for (var s = end; seen[s].Color >= 0; s = seen[s].Parent) path.Add(seen[s].Color);
            path.Reverse();
            return path;
        }

        /// <summary>
        /// A short (not always shortest) way found quickly: a beam search keeping the best positions of each move. Used to discard drafts
        /// and as the light bulb's answer in the rare case the exact search is too big.
        /// </summary>
        public static List<int> Quick(ChameleonGraph graph, RegionSet zone, int width = 24)
        {
            var beam = new List<(RegionSet zone, List<int> path, int score)> { (zone, new List<int>(), 0) };
            if (zone.Equals(graph.All)) return beam[0].path;
            var seen = new HashSet<RegionSet> { zone };
            for (int move = 0; move <= graph.Count; move++)
            {
                var next = new List<(RegionSet, List<int>, int)>();
                foreach (var b in beam)
                {
                    var border = graph.Border(b.zone);
                    for (int c = 0; c < ChameleonLayout.PaletteSize; c++)
                    {
                        var add = border & graph.OfColor(c);
                        if (add.IsEmpty) continue;
                        var z = b.zone | add;
                        if (!seen.Add(z)) continue;
                        var path = new List<int>(b.path) { c };
                        if (z.Equals(graph.All)) return path;
                        next.Add((z, path, graph.Bound(z) * 1000 - graph.CellsIn(z)));
                    }
                }
                if (next.Count == 0) break;
                next.Sort((a, b) => a.Item3.CompareTo(b.Item3));
                if (next.Count > width) next.RemoveRange(width, next.Count - width);
                beam = next;
            }
            return null;
        }

        /// <summary>
        /// Moves needed by a player who does not think: the colors touched in turn, always in the same order (the best of the starting
        /// colors). A level that this solves in the minimum is trivial.
        /// </summary>
        public static int InTurn(ChameleonGraph graph)
        {
            int best = int.MaxValue;
            for (int first = 0; first < ChameleonLayout.PaletteSize; first++)
            {
                var zone = graph.Start;
                int moves = 0;
                for (int i = 0; !zone.Equals(graph.All) && i < 1000; i++)
                {
                    var add = graph.Border(zone) & graph.OfColor((first + i) % ChameleonLayout.PaletteSize);
                    if (add.IsEmpty) continue;
                    zone |= add;
                    moves++;
                }
                if (moves < best) best = moves;
            }
            return best;
        }
    }
}
