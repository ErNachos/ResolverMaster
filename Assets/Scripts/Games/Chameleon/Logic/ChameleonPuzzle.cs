using System.Collections.Generic;
using ResolverMaster.Core.Puzzle;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>One move: the color taken, with the zone before it (for the undo).</summary>
    public readonly struct ChameleonMove
    {
        public readonly int Color, ColorBefore;
        public readonly RegionSet Before;

        public ChameleonMove(int color, int colorBefore, RegionSet before)
        {
            Color = color;
            ColorBefore = colorBefore;
            Before = before;
        }
    }

    /// <summary>
    /// The rules of Cami: Cami's zone is the group of same colored squares of the start square. Touching a square next to the zone with
    /// another color turns the zone to that color, so it joins every square of that color it touches (one move). Solved when every
    /// square that is not a stone is in the zone.
    /// </summary>
    public sealed class ChameleonPuzzle : PuzzleBase<ChameleonLevel, ChameleonMove>
    {
        /// <summary>Most states of an exact search made while playing (light bulb off the saved solution).</summary>
        public int MaxStates = 600000;

        int[] _path = new int[0];

        public ChameleonGraph Graph { get; private set; }
        public ChameleonLayout Layout => Graph?.Layout;
        public RegionSet Zone { get; private set; }
        public int ZoneColor { get; private set; }
        public override int MinMoves => Level?.minMoves ?? 0;

        public bool InZone(int cell)
        {
            int r = Graph.RegionOf[cell];
            return r >= 0 && Zone.Has(r);
        }

        /// <summary>The color shown by a square (-1 = stone).</summary>
        public int ColorAt(int cell) => InZone(cell) ? ZoneColor : Layout.Color(cell);

        /// <summary>The color a tap on <paramref name="cell"/> would take, or -1: a stone, the zone's color, or a square not next to the zone.</summary>
        public int ColorOfTap(int cell)
        {
            if (Graph == null || cell < 0 || cell >= Layout.CellCount || Layout.IsStone(cell) || InZone(cell)) return -1;
            int color = Layout.Color(cell);
            if (color == ZoneColor) return -1;
            for (int d = 0; d < 4; d++)
            {
                int n = Layout.Neighbor(cell, d);
                if (n >= 0 && InZone(n)) return color;
            }
            return -1;
        }

        /// <returns>False if the square cannot be touched or the move limit is reached.</returns>
        public bool Tap(int cell)
        {
            int color = ColorOfTap(cell);
            return color >= 0 && ApplyMove(MoveOf(color));
        }

        ChameleonMove MoveOf(int color) => new ChameleonMove(color, ZoneColor, Zone);

        /// <summary>The moves as color indices, oldest first (Challenge save).</summary>
        public IReadOnlyList<int> EncodedHistory()
        {
            var list = new List<int>();
            foreach (var m in History) list.Add(m.Color);
            return list;
        }

        /// <summary>Restarts and applies saved colors; false if one is not possible.</summary>
        public bool ReplayEncoded(IReadOnlyList<int> colors)
        {
            Restart();
            foreach (var c in colors)
                if (!ApplyMove(MoveOf(c))) return false;
            return true;
        }

        /// <summary>
        /// The next color of a shortest way from the current zone, or -1 when solved. From the saved solution when the player is still on
        /// it (at once), otherwise searched (a few milliseconds on a PC, well below a second on a phone).
        /// </summary>
        public int FindHint()
        {
            if (Graph == null || IsSolved) return -1;
            var zone = Graph.Start;
            for (int i = 0; i < _path.Length; i++)
            {
                if (zone.Equals(Zone)) return _path[i];
                zone |= Graph.Border(zone) & Graph.OfColor(_path[i]);
            }
            var way = ChameleonSolver.Solve(Graph, Zone, MaxStates) ?? ChameleonSolver.Quick(Graph, Zone, 200);
            return way == null || way.Count == 0 ? -1 : way[0];
        }

        /// <summary>The light bulb's move (it counts 1, ErNa-011).</summary>
        public bool ApplyHintColor(int color) => color >= 0 && ApplyHintMove(MoveOf(color));

        protected override void OnLoad(ChameleonLevel level)
        {
            Graph = new ChameleonGraph(level.CreateLayout());
            Zone = Graph.Start;
            ZoneColor = Graph.Color[0];
            var text = level.solution ?? "";
            _path = new int[text.Length];
            for (int i = 0; i < text.Length; i++) _path[i] = text[i] - '0';
        }

        protected override bool TryApply(ChameleonMove move)
        {
            if (move.Color == ZoneColor || move.Color < 0 || move.Color >= ChameleonLayout.PaletteSize) return false;
            var add = Graph.Border(Zone) & Graph.OfColor(move.Color);
            if (add.IsEmpty) return false;
            Zone |= add;
            ZoneColor = move.Color;
            return true;
        }

        protected override void Revert(ChameleonMove move)
        {
            Zone = move.Before;
            ZoneColor = move.ColorBefore;
        }

        protected override bool CheckSolved() => Zone.Equals(Graph.All);
    }
}
