using System;
using System.Collections.Generic;
using ResolverMaster.Core.Puzzle;

namespace ResolverMaster.Games.TrafficJam
{
    /// <summary>
    /// TJ-002: how a level looks, from its seed (pure logic, the same level always looks the same): the drawing and the front of every
    /// vehicle and the drawing of every obstacle. Target cars use their own drawing (red or blue; worried while waiting, happy when they
    /// leave) and face their exit; the other vehicles get a car or truck drawing (color and expression) and a front along their line from
    /// the seed; obstacles one of the drawings the chapter theme allows (<see cref="ThemeVariants"/>, Core). Sprite names are the files of
    /// Assets/Art/TrafficJam (Tools/Art/make_trafficjam_art.py); the drawings have their front up, the board turns them.
    /// TJ-003: cars and trucks come in the 7 paints of <see cref="PaintNames"/>; the paint of each vehicle is chosen with the Core
    /// <see cref="ColorAssignment"/> on the vehicles as they stand at the start of the level: vehicles that touch get different paints
    /// (and not similar ones, nor one that recalls the target car they touch), paints used evenly, from the seed. Undo, restart and a
    /// resumed game never change it (always the start position).
    /// </summary>
    public sealed class TrafficLook
    {
        /// <summary><see cref="ArtVariants"/> groups (11 and 12 are the TJ-001 color and front choices, kept).</summary>
        public const int CarGroup = 11, FrontGroup = 12, TruckGroup = 13, ObstacleGroup = 14;

        /// <summary>TJ-003: the paints of the other vehicles (same order as TrafficJamConfig.vehicleColors); red and blue are never here.</summary>
        public static readonly string[] PaintNames = { "Yellow", "Green", "Purple", "Pink", "Orange", "Teal", "DarkGrey" };
        public static readonly string[] CarNames = Array.ConvertAll(PaintNames, p => "Car_" + p);
        public static readonly string[] TruckNames = Array.ConvertAll(PaintNames, p => "Truck_" + p);

        /// <summary>Color index of target car <paramref name="target"/> in <see cref="ColorAssignment"/> (after the paints).</summary>
        public static int TargetColorIndex(int target) => PaintNames.Length + target;
        public static readonly string[] ObstacleNames = { "Obstacle_Barrier", "Obstacle_Manhole", "Obstacle_Rock", "Obstacle_Trash" };

        /// <summary>Every drawing of the game (the validator and the tests check they all exist).</summary>
        public static IEnumerable<string> AllNames()
        {
            for (int t = 0; t < 2; t++)
            {
                yield return TargetName(t, false);
                yield return TargetName(t, true);
            }
            foreach (var n in CarNames) yield return n;
            foreach (var n in TruckNames) yield return n;
            foreach (var n in ObstacleNames) yield return n;
        }

        /// <summary>The drawing of target car <paramref name="target"/> (0 red, 1 blue): happy from the moment it starts to leave.</summary>
        public static string TargetName(int target, bool leaving) => (target == 1 ? "Target_Blue_" : "Target_Red_") + (leaving ? "Happy" : "Worried");

        /// <summary>Per vehicle: its drawing (target cars: the worried one), and its front (SquareTopology direction: 0 up .. 3 left).</summary>
        public readonly string[] Vehicles;
        public readonly int[] Front;
        /// <summary>Per vehicle: its paint, index in <see cref="PaintNames"/>, <see cref="CarNames"/> and <see cref="TruckNames"/> (-1 for target cars).</summary>
        public readonly int[] Variant;
        /// <summary>The obstacle cells in reading order, and the drawing of each.</summary>
        public readonly int[] ObstacleCells;
        public readonly string[] Obstacles;

        TrafficLook(int vehicles, int obstacles)
        {
            Vehicles = new string[vehicles];
            Front = new int[vehicles];
            Variant = new int[vehicles];
            ObstacleCells = new int[obstacles];
            Obstacles = new string[obstacles];
        }

        /// <param name="start">The packed start position of the level (the paints follow who touches whom there).</param>
        /// <param name="allowedObstacles">The obstacle drawings the theme allows (all of them in the Challenge).</param>
        /// <param name="similar">Two color indices (paints, then the target cars) too alike to sit side by side; null: none.</param>
        public static TrafficLook For(TrafficLayout layout, ulong start, int seed, IReadOnlyList<string> allowedObstacles, Func<int, int, bool> similar = null)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (allowedObstacles == null || allowedObstacles.Count == 0) allowedObstacles = ObstacleNames;
            var look = new TrafficLook(layout.VehicleCount, layout.ObstacleCount);
            int others = 0;
            var paints = AssignPaints(layout, start, seed, similar);
            for (int i = 0; i < layout.VehicleCount; i++)
            {
                var v = layout.Vehicles[i];
                if (v.IsTarget)
                {
                    look.Vehicles[i] = TargetName(v.Target, false);
                    look.Front[i] = v.ExitSide;
                    look.Variant[i] = -1;
                    continue;
                }
                bool truck = v.Kind == VehicleKind.Truck;
                int variant = paints[i];
                look.Variant[i] = variant;
                look.Vehicles[i] = truck ? TruckNames[variant] : CarNames[variant];
                bool flip = ArtVariants.Pick(seed, FrontGroup, others++, 2) == 1;
                look.Front[i] = v.Horizontal ? (flip ? SquareTopology.Left : SquareTopology.Right) : (flip ? SquareTopology.Down : SquareTopology.Up);
            }
            int k = 0;
            for (int c = 0; c < layout.CellCount; c++)
            {
                if ((layout.Obstacles >> c & 1) == 0) continue;
                look.ObstacleCells[k] = c;
                look.Obstacles[k] = ArtVariants.Pick(seed, ObstacleGroup, k, allowedObstacles);
                k++;
            }
            return look;
        }

        /// <summary>TJ-003: the vehicles each one touches (side by side, not diagonally) at the start position.</summary>
        public static List<int>[] Neighbours(TrafficLayout layout, ulong start)
        {
            int n = layout.VehicleCount;
            var owner = new int[layout.CellCount];
            for (int c = 0; c < owner.Length; c++) owner[c] = -1;
            for (int i = 0; i < n; i++)
            {
                int p = layout.Pos(start, i);
                if (p == TrafficLayout.Exited) continue;
                for (int k = 0; k < layout.Vehicles[i].Length; k++) owner[layout.Cell(i, p + k)] = i;
            }
            var result = new List<int>[n];
            for (int i = 0; i < n; i++) result[i] = new List<int>();
            int w = layout.Width;
            for (int c = 0; c < owner.Length; c++)
            {
                int a = owner[c];
                if (a < 0) continue;
                int x = c % w;
                if (x + 1 < w) Link(result, a, owner[c + 1]);
                if (c + w < owner.Length) Link(result, a, owner[c + w]);
            }
            return result;
        }

        static void Link(List<int>[] lists, int a, int b)
        {
            if (b < 0 || a == b || lists[a].Contains(b)) return;
            lists[a].Add(b);
            lists[b].Add(a);
        }

        static int[] AssignPaints(TrafficLayout layout, ulong start, int seed, Func<int, int, bool> similar)
        {
            var neighbours = Neighbours(layout, start);
            var preset = new int[layout.VehicleCount];
            for (int i = 0; i < preset.Length; i++)
                preset[i] = layout.Vehicles[i].IsTarget ? TargetColorIndex(layout.Vehicles[i].Target) : -1;
            return ColorAssignment.Assign(neighbours, PaintNames.Length, seed, CarGroup, similar, preset);
        }
    }
}
