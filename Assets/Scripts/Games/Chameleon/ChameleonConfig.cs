using System.Collections.Generic;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.UI.Themes;
using UnityEngine;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// The single parameter file of Cami: colors, sizes, animation times, generator limits, chapters and difficulty tables.
    /// Asset: Assets/Resources/Games/Chameleon/ChameleonConfig.asset (Setup > Ensure Config Assets).
    /// </summary>
    [CreateAssetMenu(menuName = "Resolver Master/Chameleon Config", fileName = "ChameleonConfig")]
    public sealed class ChameleonConfig : ScriptableObject
    {
        public const string ResourcesPath = "Games/Chameleon/ChameleonConfig";

        [Header("Colors: green, yellow, blue, purple, pink, orange (no red: red and green never meet); each has its own pattern")]
        public List<Color> colors = new List<Color>
        {
            new Color32(0x58, 0xB3, 0x4C, 0xFF), new Color32(0xF7, 0xD0, 0x48, 0xFF), new Color32(0x4F, 0x97, 0xDB, 0xFF),
            new Color32(0x8D, 0x5F, 0xC0, 0xFF), new Color32(0xF4, 0x9A, 0xC4, 0xFF), new Color32(0xEE, 0x85, 0x35, 0xFF),
        };
        public Color stone = new Color32(0x9A, 0x9C, 0xA0, 0xFF);
        /// <summary>How much darker (pattern) a color gets: visible but quiet.</summary>
        [Range(0f, 0.5f)] public float patternShade = 0.2f;
        public int spritePixelsPerCell = 192;

        [Header("Board")]
        public float boardInset = 26;
        public float compactCellBelow = 150;
        [Range(0.3f, 1f)] public float compactFrameScale = 0.5f;
        public float compactOverflow = 16;
        /// <summary>Height of the band of the sky over the grid, where the bird flies (canvas units).</summary>
        public float skyHeight = 210;
        /// <summary>Cami and the bird, in canvas units (the bird) and in cells (Cami).</summary>
        public float birdHeight = 185;
        public float camiSize = 1.16f;
        /// <summary>Visibility of Cami once hidden.</summary>
        [Range(0f, 1f)] public float hiddenAlpha = 0.28f;

        [Header("Animation (seconds, real time)")]
        /// <summary>The wave of a move from Cami to the farthest square, plus the pop of one square (together below 0.4 s).</summary>
        public float waveTime = 0.26f;
        public float popTime = 0.12f;
        public float winHide = 0.35f;
        public float winBird = 1.2f;
        public float lossDive = 0.55f;
        public float lossCarry = 0.75f;

        [Header("Generator")]
        /// <summary>Story (Editor): attempts per seed and solver states per draft.</summary>
        public int storyMaxAttempts = 40000;
        public int storyMaxStates = 600000;
        public int storySeedBase = 7101000;
        /// <summary>Challenge (phone): attempts per seed and solver states per draft.</summary>
        public int challengeMaxAttempts = 1500;
        public int challengeMaxStates = 200000;

        [Header("Long Story levels (CM-002: chapters 8-10, levels after LongStory.PublishedLevels)")]
        /// <summary>Boards tried per seed; a long level is also refused when the greedy way almost solves it.</summary>
        public int longStoryMaxAttempts = 1500000;

        [Header("Story chapters (9 levels each, in order)")]
        public List<ChapterTheme> chapters = new List<ChapterTheme>
        {
            new ChapterTheme(ChameleonKeys.Chapter1, "landscape", new Color32(0xA9, 0xC9, 0x7E, 0xFF), ThemeConfig.CamiMeadow),
            new ChapterTheme(ChameleonKeys.Chapter2, "game_chameleon", new Color32(0x8F, 0xB0, 0x86, 0xFF), ThemeConfig.CamiWoods),
            new ChapterTheme(ChameleonKeys.Chapter3, "water_drop", new Color32(0x9F, 0xC3, 0xBC, 0xFF), ThemeConfig.CamiStream),
            new ChapterTheme(ChameleonKeys.Chapter4, "palette", new Color32(0x86, 0xB0, 0x6E, 0xFF), ThemeConfig.CamiJungle),
            new ChapterTheme(ChameleonKeys.Chapter5, "storefront", new Color32(0xC9, 0xB0, 0x8C, 0xFF), ThemeConfig.CamiMarket),
            new ChapterTheme(ChameleonKeys.Chapter6, "waves", new Color32(0xB6, 0xC9, 0xB8, 0xFF), ThemeConfig.CamiReef),
            new ChapterTheme(ChameleonKeys.Chapter7, "castle", new Color32(0xBF, 0xB2, 0x93, 0xFF), ThemeConfig.CamiTemple),
            // CM-002
            new ChapterTheme(ChameleonKeys.Chapter8, "terrain", new Color32(0x9F, 0xC3, 0xBC, 0xFF), ThemeConfig.CamiStream),
            new ChapterTheme(ChameleonKeys.Chapter9, "landscape", new Color32(0x8F, 0xB0, 0x86, 0xFF), ThemeConfig.CamiWoods),
            new ChapterTheme(ChameleonKeys.Chapter10, "crown", new Color32(0xBF, 0xB2, 0x93, 0xFF), ThemeConfig.CamiTemple),
        };

        [Header("Difficulty")]
        public DifficultyTable storyDifficulty = ChameleonDifficulty.Story();
        public DifficultyTable challengeDifficulty = ChameleonDifficulty.Challenge();
        public ChallengeSettings challenge = new ChallengeSettings { dailyTiers = { "ch-2", "ch-4", "ch-6", "ch-8", "ch-10" } };

        public Color ColorOf(int index) => index >= 0 && index < colors.Count ? colors[index] : stone;

        public ChameleonChallenge CreateChallenge() => new ChameleonChallenge(challengeDifficulty, challenge, challengeMaxAttempts, challengeMaxStates);

        public static ChameleonConfig LoadOrDefault()
        {
            var cfg = Resources.Load<ChameleonConfig>(ResourcesPath);
            if (cfg != null) return cfg;
            Debug.LogWarning("ChameleonConfig missing in Resources/" + ResourcesPath + ": default values used.");
            return CreateInstance<ChameleonConfig>();
        }
    }
}
