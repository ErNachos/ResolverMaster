using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.UI;
using ResolverMaster.Core.UI.Themes;
using ResolverMaster.Games.Chameleon;
using ResolverMaster.Games.Chameleon.View;
using UnityEditor;
using UnityEngine;

namespace ResolverMaster.Editor.Validation
{
    /// <summary>
    /// CM-001, Cami: palette (6 colors far apart, never red), chapters with icon, theme and texts in every language; the Story levels,
    /// 9 per chapter, numbered in order, readable, different from each other, inside their tier, saved minimum = the exact solver, a
    /// saved solution of that length that solves them; no chapter easier than the one before; the first Challenge level needs at least
    /// 8 moves and the Challenge never goes down; every drawing present and in the sprite library.
    /// </summary>
    public sealed class ChameleonStoryCheck : IValidationCheck
    {
        const int FirstChallengeMoves = 8;

        public string Name => "Chameleon";

        public void Run(ValidationReport report)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<ChameleonConfig>(ConfigAssets.ChameleonConfigPath);
            if (cfg == null)
            {
                report.Error($"{ConfigAssets.ChameleonConfigPath} missing: run Resolver Master > Setup > Ensure Config Assets");
                return;
            }
            CheckConfig(cfg, report);
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(ConfigAssets.ChameleonStoryPath);
            var set = text != null ? JsonUtility.FromJson<ChameleonLevelSet>(text.text) : null;
            if (set?.levels == null || set.levels.Count == 0)
            {
                report.Error($"{ConfigAssets.ChameleonStoryPath} missing or empty: run Resolver Master > Cami > Genera livelli Storia");
                return;
            }
            int last = cfg.storyDifficulty.LastLevel;
            if (set.levels.Count != last) report.Error($"{set.levels.Count} Story levels saved, the difficulty table has {last}");
            var book = ChameleonModule.BuildBook(set.levels, cfg.chapters);
            if (book.LevelCount != set.levels.Count) report.Error($"chapters cover {book.LevelCount} of {set.levels.Count} levels (chapter numbers out of order?)");
            foreach (var chapter in book.Chapters)
            {
                if (chapter.LevelCount != StoryBook.LevelsPerChapter)
                    report.Error($"chapter {chapter.Number} has {chapter.LevelCount} levels, expected {StoryBook.LevelsPerChapter}");
                if (chapter.Number > cfg.chapters.Count) report.Error($"chapter {chapter.Number} has no name/theme in ChameleonConfig.chapters");
            }

            var checks = set.levels.Select((l, i) => Task.Run(() => CheckLevel(cfg, l, i))).ToArray();
            Task.WaitAll(checks);
            foreach (var t in checks)
            foreach (var message in t.Result)
                report.Error(message);

            foreach (var group in set.levels.GroupBy(l => l.cells).Where(g => g.Count() > 1))
                report.Error($"levels {string.Join(", ", group.Select(l => l.number))} have the same grid");
            var chapters = set.levels.GroupBy(l => l.chapter).OrderBy(g => g.Key).ToList();
            for (int i = 1; i < chapters.Count; i++)
                if (chapters[i].Min(l => l.minMoves) < chapters[i - 1].Min(l => l.minMoves) || chapters[i].Max(l => l.minMoves) < chapters[i - 1].Max(l => l.minMoves))
                    report.Error($"chapter {chapters[i].Key} is easier than chapter {chapters[i - 1].Key}");

            CheckArt(report);
            CheckDrawnScenery(report);
        }

        /// <summary>CM-002: the drawn stone in the library, the 7 backgrounds linked to their themes at 1080x2520.</summary>
        static void CheckDrawnScenery(ValidationReport report)
        {
            var lib = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.ChameleonArtPath);
            if (lib == null || !lib.Has(ChameleonArt.DrawnStone))
                report.Error("the drawn stone is not in the Cami sprite library: run Resolver Master > Cami > Importa disegni");
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ConfigAssets.ThemeConfigPath);
            if (themes == null) return;
            foreach (var (id, file) in ConfigAssets.CamiBackdrops)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ConfigAssets.BackdropPath(file));
                var theme = themes.themes.Find(t => t != null && t.id == id);
                if (sprite == null) report.Error($"{ConfigAssets.BackdropPath(file)} missing: run Resolver Master > Cami > Importa disegni");
                else if (sprite.rect.width != 1080 || sprite.rect.height != 2520) report.Error($"{file}: {sprite.rect.width}x{sprite.rect.height}, expected 1080x2520");
                else if (theme == null || theme.backdropImage != sprite) report.Error($"theme '{id}' does not use {file}: run Resolver Master > Setup > Ensure Config Assets");
            }
        }

        static void CheckConfig(ChameleonConfig cfg, ValidationReport report)
        {
            if (cfg.colors.Count != ChameleonLayout.PaletteSize) report.Error($"ChameleonConfig.colors needs {ChameleonLayout.PaletteSize} colors");
            for (int i = 0; i < cfg.colors.Count; i++)
            {
                Color.RGBToHSV(cfg.colors[i], out float hue, out float sat, out _);
                if (sat > 0.5f && (hue * 360f < 15f || hue * 360f > 345f)) report.Error($"color {i} is a red: red and green must never meet in a level");
                for (int j = i + 1; j < cfg.colors.Count; j++)
                    if (ColorVision.DeltaE(cfg.colors[i], cfg.colors[j]) < 25f) report.Error($"colors {i} and {j} are too close (delta E < 25)");
            }
            int last = cfg.storyDifficulty.LastLevel;
            if (last == 0) report.Error("Story difficulty table is empty");
            for (int n = 1; n <= last; n++)
                if (cfg.storyDifficulty.ForLevel(n) == null) report.Error($"no difficulty tier covers level {n}");
            foreach (var tier in cfg.storyDifficulty.tiers.Concat(cfg.challengeDifficulty.tiers))
            {
                var s = ChameleonGenerator.Settings.FromTier(tier, 1, 1000);
                if (s.Width < 4 || s.Height <= s.Width || s.Width * s.Height > ChameleonLayout.MaxCells || s.Width > 10)
                    report.Error($"tier {tier.id}: grid {s.Width}x{s.Height} (vertical grids up to 10 columns)");
                if (s.Colors < 3 || s.Colors > ChameleonLayout.PaletteSize) report.Error($"tier {tier.id}: {s.Colors} colors (3 to 6)");
            }
            var challenge = cfg.challengeDifficulty.tiers.OrderBy(t => t.firstLevel).ToList();
            if (challenge.Count == 0 || challenge[0].Get(ChameleonDifficulty.MinMoves).min < FirstChallengeMoves)
                report.Error($"the first Challenge level needs at least {FirstChallengeMoves} moves");
            for (int i = 1; i < challenge.Count; i++)
                if (challenge[i].Get(ChameleonDifficulty.MinMoves).min < challenge[i - 1].Get(ChameleonDifficulty.MinMoves).max)
                    report.Error($"Challenge tier {challenge[i].id} can be easier than the one before");
            var icons = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.IconLibraryPath);
            if (icons != null)
                foreach (var chapter in cfg.chapters)
                    if (!icons.Has(chapter.icon)) report.Error($"chapter icon '{chapter.icon}' missing in the IconLibrary");
            var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ConfigAssets.ThemeConfigPath);
            for (int i = 0; i < cfg.chapters.Count; i++)
            {
                var id = cfg.chapters[i].theme;
                if (string.IsNullOrEmpty(id)) report.Error($"chapter {i + 1}: no theme (ChameleonConfig.chapters[{i}].theme)");
                else if (themes != null && !themes.Catalog.Has(id)) report.Error($"chapter {i + 1}: theme '{id}' does not exist in ThemeConfig");
            }
            var loc = LocalizationLoader.Load(Language.English);
            var keys = typeof(ChameleonKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .Concat(cfg.chapters.Select(c => c.nameKey));
            foreach (var key in keys.Distinct())
            foreach (var lang in LanguageCodes.All)
                if (!loc.Has(lang, key)) report.Error($"key '{key}' used by Cami is missing in '{LanguageCodes.ToCode(lang)}'");
        }

        static List<string> CheckLevel(ChameleonConfig cfg, ChameleonLevel level, int i)
        {
            var issues = new List<string>();
            string id = $"level {i + 1}";
            if (level.number != i + 1) issues.Add($"{id}: number is {level.number}");
            int chapter = i / StoryBook.LevelsPerChapter + 1, index = i % StoryBook.LevelsPerChapter;
            if (level.chapter != chapter || level.index != index)
                issues.Add($"{id}: saved as chapter {level.chapter} index {level.index}, expected chapter {chapter} index {index}");
            ChameleonLayout layout;
            try { layout = level.CreateLayout(); }
            catch (FormatException e)
            {
                issues.Add($"{id}: cells not readable: {e.Message}");
                return issues;
            }
            if (layout.Width != level.width || layout.Height != level.height)
                issues.Add($"{id}: cells are {layout.Width}x{layout.Height}, data says {level.width}x{level.height}");
            if (!ChameleonGenerator.Connected(layout)) issues.Add($"{id}: stones cut some squares off");
            var tier = cfg.storyDifficulty.ForLevel(level.number);
            if (tier != null)
            {
                var s = ChameleonGenerator.Settings.FromTier(tier, 1, 1000);
                if (layout.Width != s.Width || layout.Height != s.Height || layout.ColorCount != s.Colors || layout.StoneCount != s.Stones)
                    issues.Add($"{id}: does not match tier {tier.id} (grid, colors or stones)");
                if (level.minMoves < s.MinMoves || level.minMoves > s.MaxMoves) issues.Add($"{id}: {level.minMoves} moves outside tier {tier.id}");
            }
            var graph = new ChameleonGraph(layout);
            var way = ChameleonSolver.Solve(graph, graph.Start, cfg.storyMaxStates);
            if (way == null) issues.Add($"{id}: the solver finds no solution within {cfg.storyMaxStates} states");
            else if (way.Count != level.minMoves) issues.Add($"{id}: saved minimum moves {level.minMoves}, solver finds {way.Count}");
            var puzzle = new ChameleonPuzzle();
            puzzle.Load(level);
            var colors = (level.solution ?? "").Select(c => c - '0').ToList();
            if (colors.Count != level.minMoves || !puzzle.ReplayEncoded(colors) || !puzzle.IsSolved)
                issues.Add($"{id}: the saved solution does not solve it in {level.minMoves} moves");
            return issues;
        }

        static void CheckArt(ValidationReport report)
        {
            var lib = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.ChameleonArtPath);
            if (lib == null) report.Error($"{UiKitAssets.ChameleonArtPath} missing: run Resolver Master > UI Kit > Rebuild Sprite Libraries");
            var sizes = new Dictionary<bool, Vector2>();   // one canvas per family: Cami (false), the bird (true)
            foreach (var name in ChameleonArt.AllNames())
            {
                string path = $"{ChameleonArt.AssetDir}/{name}.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    report.Error($"{path} missing or not a sprite: run Resolver Master > Cami > Importa disegni");
                    continue;
                }
                if (lib != null && lib.Get(name) != sprite) report.Error($"'{name}' not linked in the Cami sprite library: run Resolver Master > UI Kit > Rebuild Sprite Libraries");
                bool bird = name.StartsWith("Bird_", StringComparison.Ordinal);
                float w = sprite.rect.width, h = sprite.rect.height;
                int largest = bird ? ChameleonArt.BirdCanvasWidth : ChameleonArt.CamiCanvas;
                float ratio = bird ? (float)ChameleonArt.BirdCanvasWidth / ChameleonArt.BirdCanvasHeight : 1f;
                if (w > largest || Mathf.Abs(w - h * ratio) > 1f) report.Error($"{path}: {w}x{h}, expected width/height {ratio:0.00} and width at most {largest}");
                if (!sizes.TryGetValue(bird, out var size)) sizes[bird] = sprite.rect.size;
                else if (size != sprite.rect.size) report.Error($"{path}: {w}x{h}, the other drawings of the family are {size.x}x{size.y}");
                if (AssetImporter.GetAtPath(path) is TextureImporter imp && imp.textureCompression != TextureImporterCompression.Uncompressed)
                    report.Error($"{path}: compressed import ({imp.textureCompression})");
            }
        }
    }
}
