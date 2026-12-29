using System;
using System.Collections.Generic;
using System.Linq;
using ResolverMaster.Core.Puzzle;
using UnityEditor;
using UnityEngine;

namespace ResolverMaster.Editor.Validation
{
    /// <summary>
    /// CM-002: the levels already published are exactly as they were (fingerprint of number, chapter, place, minimum and pieces); Traffic
    /// jam, Pino and Cami have 10 chapters; from chapter 8 on the minimum moves never go down and no new level is too alike another one.
    /// </summary>
    public sealed class LongStoryCheck : IValidationCheck
    {
        public string Name => "LongStory";

        public const int Levels = 90;

        public readonly struct Game
        {
            public readonly string Id, Path, Fingerprint;
            public readonly int Published, Total;
            public readonly Func<string, string, float> Alike;

            public Game(string id, string path, int published, int total, string fingerprint, Func<string, string, float> alike)
            {
                Id = id;
                Path = path;
                Published = published;
                Total = total;
                Fingerprint = fingerprint;
                Alike = alike;
            }
        }

        public static readonly Game[] Games =
        {
            new Game("plumber", ConfigAssets.PlumberStoryPath, 162, 162, "a9c84d604779c4754771130f99d8bbcf10049f0a87e8081b8c6327feb9246811", null),
            new Game("trafficjam", ConfigAssets.TrafficJamStoryPath, LongStory.PublishedLevels, Levels,
                "c8a5e82655207ec313dde4bf70100cc607c4784143ea0748c5c44478257dfc33", LongStory.SharedTokens),
            new Game("penguin", ConfigAssets.PenguinStoryPath, LongStory.PublishedLevels, Levels,
                "f1ba357fd03767158a8129c4fe4d7e195b9b38945ac8093406a51e300890ed7c",
                (a, b) => LongStory.SharedCells(a.Substring(a.IndexOf(':') + 1), b.Substring(b.IndexOf(':') + 1), '.')),
            new Game("chameleon", ConfigAssets.ChameleonStoryPath, LongStory.PublishedLevels, Levels,
                "fade037097171ac9c1066124471706ac2127a49243b419b37b93f1d1205c9f80", (a, b) => LongStory.SharedCells(a, b)),
        };

        [Serializable]
        public sealed class Level
        {
            public int number, chapter, index, minMoves;
            public string cells;
        }

        [Serializable]
        sealed class LevelSet
        {
            public List<Level> levels;
        }

        public static List<Level> Load(Game game)
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(game.Path);
            return text == null ? new List<Level>() : JsonUtility.FromJson<LevelSet>(text.text)?.levels ?? new List<Level>();
        }

        public static string FingerprintOf(IEnumerable<Level> levels) =>
            LongStory.Fingerprint(levels.Select(l => LongStory.Line(l.number, l.chapter, l.index, l.minMoves, l.cells)));

        public void Run(ValidationReport report)
        {
            foreach (var game in Games)
            {
                var levels = Load(game);
                if (levels.Count != game.Total)
                {
                    report.Error($"{game.Id}: {levels.Count} Story levels, expected {game.Total}");
                    continue;
                }
                if (FingerprintOf(levels.Take(game.Published)) != game.Fingerprint)
                    report.Error($"{game.Id}: the first {game.Published} levels are not the published ones (order, minimum or pieces changed)");
                for (int i = game.Published; i < levels.Count; i++)
                {
                    var l = levels[i];
                    if (l.minMoves < levels[i - 1].minMoves) report.Error($"{game.Id} level {l.number}: {l.minMoves} moves, fewer than level {l.number - 1}");
                    for (int j = 0; j < i; j++)
                    {
                        float alike = game.Alike(l.cells, levels[j].cells);
                        if (alike >= LongStory.TooSimilar)
                            report.Error($"{game.Id} level {l.number}: too alike level {levels[j].number} ({alike:P0} in common)");
                    }
                }
            }
        }
    }
}
