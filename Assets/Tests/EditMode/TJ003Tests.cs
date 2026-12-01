using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.UI;
using ResolverMaster.Games.TrafficJam;

namespace ResolverMaster.Tests
{
    /// <summary>TJ-003: 7 paints for the other vehicles, given so that neighbours differ, evenly and always the same way.</summary>
    public sealed class TJ003Tests
    {
        [Test]
        public void ColorAssignment_NeighboursDiffer_Balanced_Deterministic_PresetKept()
        {
            // a 4x4 grid of pieces, each touching its 4 neighbours; piece 5 has a fixed color outside the palette (like a target car)
            var neighbours = new List<IReadOnlyList<int>>();
            for (int i = 0; i < 16; i++)
            {
                var list = new List<int>();
                if (i % 4 > 0) list.Add(i - 1);
                if (i % 4 < 3) list.Add(i + 1);
                if (i >= 4) list.Add(i - 4);
                if (i < 12) list.Add(i + 4);
                neighbours.Add(list);
            }
            var preset = Enumerable.Repeat(-1, 16).ToArray();
            preset[5] = 9;
            var a = ColorAssignment.Assign(neighbours, 7, 1234, 0, (x, y) => (x == 0 && y == 9) || (x == 9 && y == 0), preset);
            CollectionAssert.AreEqual(a, ColorAssignment.Assign(neighbours, 7, 1234, 0, (x, y) => (x == 0 && y == 9) || (x == 9 && y == 0), preset));
            Assert.AreEqual(9, a[5]);
            for (int i = 0; i < 16; i++)
            foreach (int j in neighbours[i])
            {
                Assert.AreNotEqual(a[i], a[j], $"pieces {i} and {j} touch");
                if (j == 5) Assert.AreNotEqual(0, a[i], "color 0 is similar to the preset 9: never next to it");
            }
            var counts = Enumerable.Range(0, 7).Select(c => a.Count(x => x == c)).ToArray();
            Assert.LessOrEqual(counts.Max() - counts.Min(), 2, "colors used evenly");
            Assert.IsFalse(a.Where((c, i) => i != 5).Any(c => c < 0 || c >= 7));
            // another seed: another choice
            Assert.IsTrue(Enumerable.Range(1, 5).Any(k => !ColorAssignment.Assign(neighbours, 7, 1234 + k, 0, null, preset).SequenceEqual(a)));
        }

        [Test]
        public void EveryStoryLevel_TouchingVehiclesDiffer_NoRedOrBlue_EvenPaints_SameEveryTime()
        {
            var cfg = UnityEngine.ScriptableObject.CreateInstance<TrafficJamConfig>();
            try
            {
                Assert.AreEqual(TrafficLook.PaintNames.Length, cfg.vehicleColors.Count);
                Assert.GreaterOrEqual(TrafficLook.PaintNames.Length, 7);
                foreach (var paint in cfg.vehicleColors)
                foreach (var target in cfg.targetColors)
                    Assert.GreaterOrEqual(ColorVision.DeltaE(paint, target), cfg.minTargetDeltaE, "no paint recalls a target car");
                var text = UnityEngine.Resources.Load<UnityEngine.TextAsset>(TrafficJamModule.StoryResourcesPath);
                var set = UnityEngine.JsonUtility.FromJson<TrafficLevelSet>(text.text);
                foreach (var level in set.levels)
                {
                    var layout = level.CreateLayout(out var start);
                    var look = TrafficLook.For(layout, start, level.seed, TrafficLook.ObstacleNames, cfg.AreSimilar);
                    var again = TrafficLook.For(layout, start, level.seed, TrafficLook.ObstacleNames, cfg.AreSimilar);
                    CollectionAssert.AreEqual(look.Vehicles, again.Vehicles, $"level {level.number}: same colors every time");
                    var near = TrafficLook.Neighbours(layout, start);
                    var used = new int[TrafficLook.PaintNames.Length];
                    for (int i = 0; i < layout.VehicleCount; i++)
                    {
                        if (layout.Vehicles[i].IsTarget) continue;
                        int p = look.Variant[i];
                        Assert.That(p, Is.InRange(0, TrafficLook.PaintNames.Length - 1));
                        StringAssert.DoesNotContain("Red", look.Vehicles[i]);
                        StringAssert.DoesNotContain("Blue", look.Vehicles[i]);
                        used[p]++;
                        foreach (int j in near[i])
                            if (!layout.Vehicles[j].IsTarget)
                                Assert.AreNotEqual(p, look.Variant[j], $"level {level.number}: vehicles {i} and {j} touch and share a paint");
                    }
                    int others = layout.Vehicles.Count(v => !v.IsTarget);
                    int fair = (others + used.Length - 1) / used.Length;
                    Assert.LessOrEqual(used.Max(), fair + 1, $"level {level.number}: no paint dominates");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(cfg); }
        }
    }
}
