using System;
using System.Collections.Generic;
using System.IO;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.UI;
using ResolverMaster.Core.UI.Themes;
using ResolverMaster.Games.Chameleon;
using ResolverMaster.Games.Penguin;
using ResolverMaster.Games.Plumber;
using ResolverMaster.Games.TrafficJam;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ResolverMaster.Editor
{
    /// <summary>
    /// Creates the parameter files that do not exist yet, with the default values written in their classes
    /// (Core <see cref="PuzzleConfig"/> and <see cref="ThemeConfig"/>, Plumber <see cref="PlumberConfig"/>, Traffic jam
    /// <see cref="TrafficJamConfig"/>, PG-001 Pino <see cref="PenguinConfig"/>). Existing files are never overwritten; TJ-001: themes added to the classes later are appended to
    /// the existing ThemeConfig (the themes already there are not touched).
    /// Batch: -executeMethod ResolverMaster.Editor.ConfigAssets.EnsureAllBatch
    /// </summary>
    public static class ConfigAssets
    {
        public const string PuzzleConfigPath = UiKitAssets.ResourcesDir + "/PuzzleConfig.asset";
        public const string ThemeConfigPath = UiKitAssets.ResourcesDir + "/ThemeConfig.asset";
        public const string AdConfigPath = UiKitAssets.ResourcesDir + "/AdConfig.asset";
        public const string AudioConfigPath = UiKitAssets.ResourcesDir + "/AudioConfig.asset";
        public const string PlumberDir = "Assets/Resources/Games/Plumber";
        public const string PlumberConfigPath = PlumberDir + "/PlumberConfig.asset";
        public const string PlumberStoryPath = PlumberDir + "/plumber_story.json";
        public const string TrafficJamDir = "Assets/Resources/Games/TrafficJam";
        public const string TrafficJamConfigPath = TrafficJamDir + "/TrafficJamConfig.asset";
        public const string TrafficJamStoryPath = TrafficJamDir + "/trafficjam_story.json";
        public const string PenguinDir = "Assets/Resources/Games/Penguin";
        public const string PenguinConfigPath = PenguinDir + "/PenguinConfig.asset";
        public const string PenguinStoryPath = PenguinDir + "/penguin_story.json";

        public const string ChameleonDir = "Assets/Resources/Games/Chameleon";
        public const string ChameleonConfigPath = ChameleonDir + "/ChameleonConfig.asset";
        public const string ChameleonStoryPath = ChameleonDir + "/chameleon_story.json";

        [MenuItem("Resolver Master/Setup/Ensure Config Assets")]
        public static void EnsureAll()
        {
            Ensure<PuzzleConfig>(PuzzleConfigPath);
            Ensure<ResolverMaster.Core.Ads.AdConfig>(AdConfigPath);
            Ensure<ThemeConfig>(ThemeConfigPath);
            Ensure<PlumberConfig>(PlumberConfigPath);
            Ensure<TrafficJamConfig>(TrafficJamConfigPath);
            Ensure<PenguinConfig>(PenguinConfigPath);
            Ensure<ChameleonConfig>(ChameleonConfigPath);
            Ensure<ResolverMaster.Core.Audio.AudioConfig>(AudioConfigPath);
            AddMissingThemes();
            AddMissingPlumberStory();
            AddMissingStory<TrafficJamConfig>(TrafficJamConfigPath, c => c.chapters, c => c.storyDifficulty);
            AddMissingStory<PenguinConfig>(PenguinConfigPath, c => c.chapters, c => c.storyDifficulty);
            AddMissingStory<ChameleonConfig>(ChameleonConfigPath, c => c.chapters, c => c.storyDifficulty);
            LinkBackdrops();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// CM-002: appends to a game's asset the chapters and Story tiers of the class defaults that come after the ones it has; the
        /// ones already there stay as they are.
        /// </summary>
        static void AddMissingStory<T>(string path, Func<T, List<ChapterTheme>> chaptersOf, Func<T, DifficultyTable> tableOf) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) return;
            var defaults = ScriptableObject.CreateInstance<T>();
            int chapters = 0, tiers = 0;
            var mine = chaptersOf(asset);
            var theirs = chaptersOf(defaults);
            for (int i = mine.Count; i < theirs.Count; i++, chapters++) mine.Add(theirs[i]);
            var table = tableOf(asset);
            int last = table.LastLevel;
            foreach (var t in tableOf(defaults).tiers)
                if (t.firstLevel > last)
                {
                    table.tiers.Add(t);
                    tiers++;
                }
            Object.DestroyImmediate(defaults);
            if (chapters == 0 && tiers == 0) return;
            EditorUtility.SetDirty(asset);
            Debug.Log($"ConfigAssets: {chapters} chapter(s) and {tiers} Story tier(s) added to {path}");
        }

        /// <summary>CM-002: the drawn backgrounds of the Cami themes (only the ones whose file is there).</summary>
        public static readonly (string theme, string file)[] CamiBackdrops =
        {
            (ThemeConfig.CamiMeadow, "CM_bg_prato"), (ThemeConfig.CamiWoods, "CM_bg_bosco"), (ThemeConfig.CamiStream, "CM_bg_torrente"),
            (ThemeConfig.CamiJungle, "CM_bg_giungla"), (ThemeConfig.CamiMarket, "CM_bg_mercato"), (ThemeConfig.CamiReef, "CM_bg_barriera"),
            (ThemeConfig.CamiTemple, "CM_bg_tempio"),
        };

        public static string BackdropPath(string file) => ArtImportRules.BackdropDir + "Chameleon/" + file + ".png";

        static void LinkBackdrops()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            if (asset == null) return;
            bool changed = false;
            foreach (var (id, file) in CamiBackdrops)
            {
                var theme = asset.themes.Find(t => t != null && t.id == id);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackdropPath(file));
                if (theme == null || sprite == null || theme.backdropImage == sprite) continue;
                theme.backdropImage = sprite;
                changed = true;
            }
            if (!changed) return;
            asset.Invalidate();
            EditorUtility.SetDirty(asset);
        }

        /// <summary>
        /// ErNa-017: appends to PlumberConfig.asset the Story chapters and difficulty tiers of the class defaults that come after the
        /// ones it already has (new chapters); the chapters and tiers already in the asset, edited or not, stay as they are.
        /// </summary>
        public static void AddMissingPlumberStory()
        {
            var asset = AssetDatabase.LoadAssetAtPath<PlumberConfig>(PlumberConfigPath);
            if (asset == null) return;
            var defaults = ScriptableObject.CreateInstance<PlumberConfig>();
            int chapters = 0, tiers = 0;
            for (int i = asset.chapters.Count; i < defaults.chapters.Count; i++, chapters++) asset.chapters.Add(defaults.chapters[i]);
            // ErNa-018: the tiers of the levels after the frozen ones (118-162) were generated again with the hardness keys: an asset whose
            // tiers there lack them gets the new ones (the levels 1-117 and their tiers never change)
            int frozen = PlumberLevelSet.FrozenLevels;
            bool replaced = false;
            if (asset.storyDifficulty.tiers.Exists(t => t.firstLevel > frozen && !t.TryGet(PlumberDifficulty.Wrong, out _)))
            {
                asset.storyDifficulty.tiers.RemoveAll(t => t.firstLevel > frozen);
                replaced = true;
                Debug.Log($"ConfigAssets: Story tiers after level {frozen} replaced by the ErNa-018 ones");
            }
            int last = asset.storyDifficulty.LastLevel;
            foreach (var t in defaults.storyDifficulty.tiers)
                if (t.firstLevel > last)
                {
                    asset.storyDifficulty.tiers.Add(t);
                    tiers++;
                }
            Object.DestroyImmediate(defaults);
            if (chapters == 0 && tiers == 0 && !replaced) return;
            EditorUtility.SetDirty(asset);
            Debug.Log($"ConfigAssets: {chapters} chapter(s) and {tiers} Story tier(s) added to {PlumberConfigPath}");
        }

        /// <summary>
        /// TJ-001: appends to ThemeConfig.asset every theme of the class defaults whose id it does not have yet (new games bring new
        /// themes); the themes already in the asset, edited or not, stay as they are.
        /// </summary>
        public static void AddMissingThemes()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath);
            if (asset == null) return;
            var defaults = ScriptableObject.CreateInstance<ThemeConfig>();
            int added = 0;
            foreach (var t in defaults.themes)
            {
                if (asset.themes.Exists(x => x != null && x.id == t.id)) continue;
                asset.themes.Add(t);
                added++;
            }
            Object.DestroyImmediate(defaults);
            if (added == 0) return;
            asset.Invalidate();
            EditorUtility.SetDirty(asset);
            Debug.Log($"ConfigAssets: {added} new theme(s) added to {ThemeConfigPath}");
        }

        public static void EnsureAllBatch()
        {
            try
            {
                EnsureAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Overwrites the UiKitStyle, the ThemeConfig and the PlumberConfig with the default values written in their classes (used when a
        /// new style changes many defaults at once, e.g. ErNa-004, ErNa-005), then regenerates the sprites and the libraries (fonts,
        /// materials and sprites are filled again).
        /// Manual edits of those two files are lost: check them with git first.
        /// Batch only: -executeMethod ResolverMaster.Editor.ConfigAssets.ResetVisualDefaultsBatch
        /// </summary>
        public static void ResetVisualDefaultsBatch()
        {
            try
            {
                ResetToDefaults<UiKitStyle>(UiKitAssets.StylePath);
                ResetToDefaults<PlumberConfig>(PlumberConfigPath);
                ResetToDefaults<ThemeConfig>(ThemeConfigPath);
                UiKitGenerator.RegenerateSprites();
                UiKitAssets.EnsureAssets();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Overwrites only the game parameter files (PlumberConfig, ThemeConfig) with the default values of their classes (ErNa-006: new
        /// water colors, chapters 4-9, new themes and difficulty table). Check with git first that they had no manual edits.
        /// Batch only: -executeMethod ResolverMaster.Editor.ConfigAssets.ResetGameDefaultsBatch
        /// </summary>
        public static void ResetGameDefaultsBatch()
        {
            try
            {
                ResetToDefaults<PlumberConfig>(PlumberConfigPath);
                ResetToDefaults<ThemeConfig>(ThemeConfigPath);
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void ResetToDefaults<T>(string path) where T : ScriptableObject
        {
            var asset = Ensure<T>(path);
            var fresh = ScriptableObject.CreateInstance<T>();
            string name = asset.name;
            EditorUtility.CopySerialized(fresh, asset);
            asset.name = name;   // CopySerialized copies the (empty) name of the fresh instance too
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(asset);
            Debug.Log($"ConfigAssets: {path} reset to the default values of {typeof(T).Name}");
        }

        public static T Ensure<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"ConfigAssets: created {path} with default values");
            return asset;
        }
    }
}
