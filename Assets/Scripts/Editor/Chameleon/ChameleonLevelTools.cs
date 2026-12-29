using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Games.Chameleon;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ResolverMaster.Editor.Chameleon
{
    /// <summary>
    /// Cami tools (CM-001), on the model of the other games.
    /// Genera livelli Storia: every Story level of the ChameleonConfig table from its fixed seed (storySeedBase + n, then + 1000·k), in
    /// parallel, saved as game data (Resources/Games/Chameleon/chameleon_story.json) with the table in docs/chameleon-livelli.md.
    /// Batch: -executeMethod ResolverMaster.Editor.Chameleon.ChameleonLevelTools.GenerateStoryLevelsBatch
    /// </summary>
    public static class ChameleonLevelTools
    {
        public const string DocPath = "docs/chameleon-livelli.md";
        public const string ChallengeDocPath = "docs/chameleon-challenge.md";
        public const int SeedRetries = 8, SeedRetryStep = 1000;
        public const int ChallengeTrialSeed = 20261229;

        [MenuItem("Resolver Master/Cami/Genera livelli Storia")]
        public static void GenerateStoryLevels() => Debug.Log(Run());

        public static void GenerateStoryLevelsBatch() => Batch(() => Debug.Log(Run()));

        [MenuItem("Resolver Master/Cami/Prova Challenge")]
        public static void TryChallenge() => Debug.Log(ChallengeTrial(ChallengeTrialSeed));

        public static void TryChallengeBatch() => Batch(() => Debug.Log(ChallengeTrial(ChallengeTrialSeed)));

        /// <summary>
        /// Everything Cami needs after a checkout: drawings (placeholders for the missing ones), sound import, sprite libraries, config
        /// and Story levels. Batch: -executeMethod ResolverMaster.Editor.Chameleon.ChameleonLevelTools.PrepareBatch
        /// </summary>
        public static void PrepareBatch() => Batch(() =>
        {
            ChameleonPlaceholderArt.Ensure();
            ConfigAssets.EnsureAll();
            AudioTools.Import();
            UiKitAssets.RebuildSpriteLibraries();
            Debug.Log(Run());
        });

        static void Batch(Action action)
        {
            try
            {
                action();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static ChameleonConfig LoadConfig()
        {
            ConfigAssets.EnsureAll();
            return AssetDatabase.LoadAssetAtPath<ChameleonConfig>(ConfigAssets.ChameleonConfigPath);
        }

        sealed class Generated
        {
            public ChameleonLevel Level;
            public int Attempts;
            public double Ms;
        }

        /// <summary>One Story level from its fixed seed, or the next fixed ones (pure: runs on any thread).</summary>
        static Generated GenerateStoryLevel(ChameleonConfig cfg, DifficultyTier tier, int n)
        {
            var sw = Stopwatch.StartNew();
            bool isLong = LongStory.IsLong(n);
            var settings = ChameleonGenerator.Settings.FromTier(tier, isLong ? cfg.longStoryMaxAttempts : cfg.storyMaxAttempts, cfg.storyMaxStates);
            settings.RejectGreedy = isLong;
            int retries = isLong ? LongStory.SeedRetries : SeedRetries;
            for (int k = 0; k <= retries; k++)
            {
                try
                {
                    int seed = cfg.storySeedBase + n + k * SeedRetryStep;
                    var r = ChameleonGenerator.Generate(settings, seed);
                    var level = new ChameleonLevel
                    {
                        number = n, chapter = (n - 1) / StoryBook.LevelsPerChapter + 1, index = (n - 1) % StoryBook.LevelsPerChapter,
                        tier = tier.id, seed = seed, width = r.Layout.Width, height = r.Layout.Height, minMoves = r.MinMoves,
                        cells = r.Layout.ToString(), solution = ChameleonLevel.Encode(r.Solution),
                    };
                    return new Generated { Level = level, Attempts = r.Attempts + k * settings.MaxAttempts, Ms = sw.Elapsed.TotalMilliseconds };
                }
                catch (InvalidOperationException) { }
            }
            throw new InvalidOperationException($"Cami: no Story level {n} (tier {tier.id}) from {retries + 1} seeds");
        }

        static string Run()
        {
            var cfg = LoadConfig();
            var table = cfg.storyDifficulty;
            int last = table.LastLevel;
            if (last <= 0 || last % StoryBook.LevelsPerChapter != 0) throw new InvalidOperationException("ChameleonConfig: bad Story difficulty table");
            var total = Stopwatch.StartNew();
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(ConfigAssets.ChameleonStoryPath);
            var saved = (text != null ? JsonUtility.FromJson<ChameleonLevelSet>(text.text)?.levels : null)?.ToDictionary(l => l.number)
                        ?? new Dictionary<int, ChameleonLevel>();
            var tasks = Enumerable.Range(1, last).Select(n =>
            {
                var tier = table.ForLevel(n) ?? throw new InvalidOperationException($"ChameleonConfig: no difficulty tier covers level {n}");
                // published levels are never made again; added ones only when missing or out of their tier
                if (saved.TryGetValue(n, out var keep) && (!LongStory.IsLong(n) || (keep.tier == tier.id
                    && keep.minMoves >= tier.Get(ChameleonDifficulty.MinMoves).min && keep.minMoves <= tier.Get(ChameleonDifficulty.MinMoves).max)))
                    return Task.FromResult(new Generated { Level = keep });
                return Task.Run(() => GenerateStoryLevel(cfg, tier, n));
            }).ToArray();
            Task.WaitAll(tasks);
            total.Stop();
            var generated = tasks.Select(t => t.Result).ToList();
            var set = new ChameleonLevelSet { levels = generated.Select(g => g.Level).ToList() };
            Directory.CreateDirectory(ConfigAssets.ChameleonDir);
            File.WriteAllText(ConfigAssets.ChameleonStoryPath, JsonUtility.ToJson(set, true) + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ConfigAssets.ChameleonStoryPath);
            WriteDoc(cfg, generated, total.Elapsed.TotalSeconds);
            return $"ChameleonLevelTools: {last} Story levels in {total.Elapsed.TotalSeconds:0.0} s, saved in {ConfigAssets.ChameleonStoryPath}, table in {DocPath}";
        }

        static void WriteDoc(ChameleonConfig cfg, List<Generated> levels, double seconds)
        {
            var sb = new StringBuilder();
            sb.Append("# Cami — livelli della Storia\n\n");
            sb.Append("File generato da *Resolver Master > Cami > Genera livelli Storia* (non modificare a mano). Regole: `docs/chameleon-regole.md`.\n");
            sb.Append($"Dati del gioco: `{ConfigAssets.ChameleonStoryPath}`. Seed del livello n = {cfg.storySeedBase} + n (se quel seed non dà un livello: + {SeedRetryStep}, + {2 * SeedRetryStep}...). ");
            sb.Append($"Generazione: {seconds:0.0} s in parallelo. Mosse minime esatte (A*).\n\n");
            sb.Append("| Cap. | Livelli | Griglie | Colori | Sassi | Mosse minime |\n|---|---|---|---|---|---|\n");
            foreach (var chapter in levels.GroupBy(g => g.Level.chapter))
            {
                var layouts = chapter.Select(g => g.Level.CreateLayout()).ToList();
                sb.Append($"| {chapter.Key} | {chapter.First().Level.number}–{chapter.Last().Level.number} | " +
                          $"{string.Join(" → ", chapter.Select(g => g.Level.width + "x" + g.Level.height).Distinct())} | {layouts.Max(l => l.ColorCount)} | " +
                          $"{layouts.Min(l => l.StoneCount)}–{layouts.Max(l => l.StoneCount)} | {string.Join(", ", chapter.Select(g => g.Level.minMoves))} |\n");
            }
            sb.Append("\n## Livelli\n\n| Livello | Gradino | Mosse minime | Seed | Tentativi | Tempo (ms) | Griglia |\n|---:|---|---:|---:|---:|---:|---|\n");
            foreach (var g in levels)
                sb.Append($"| {g.Level.number} | {g.Level.tier} | {g.Level.minMoves} | {g.Level.seed} | {g.Attempts} | {g.Ms:0} | `{g.Level.cells}` |\n");
            Directory.CreateDirectory(Path.GetDirectoryName(DocPath));
            File.WriteAllText(DocPath, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>Prova Challenge: the levels of a run seed with the generation time of each (log + docs/chameleon-challenge.md).</summary>
        public static string ChallengeTrial(int runSeed)
        {
            var cfg = LoadConfig();
            var source = cfg.CreateChallenge();
            ChallengeRules.Generate(source, runSeed - 1, 1, 0);   // warm-up (JIT)
            var levels = new List<ChallengeLevel>();
            int lastLevel = cfg.challengeDifficulty.LastLevel;
            for (int n = 1; n <= lastLevel; n++)
            {
                var sw = Stopwatch.StartNew();
                var level = ChallengeRules.Generate(source, runSeed, n, 0);
                sw.Stop();
                level.milliseconds = sw.Elapsed.TotalMilliseconds;
                levels.Add(level);
            }
            var sb = new StringBuilder("# Cami — prova della Challenge\n\n");
            sb.Append("File generato da *Resolver Master > Cami > Prova Challenge* (non modificare a mano). ");
            sb.Append($"Seed della run {runSeed}, livelli 1–{lastLevel}, 0 cambi. Massimo = minimo + margine ");
            sb.Append($"(dal {cfg.challenge.marginStartPercent}% al {cfg.challenge.marginEndPercent}% del minimo, almeno +1).\n\n");
            sb.Append("| Livello | Gradino | Griglia | Colori | Sassi | Minimo | Massimo | Tempo (ms) |\n|---:|---|---|---:|---:|---:|---:|---:|\n");
            foreach (var l in levels)
            {
                var layout = ChameleonLayout.Parse(l.data.Split(';')[0]);
                sb.Append($"| {l.number} | {l.tierId} | {layout.Width}x{layout.Height} | {layout.ColorCount} | {layout.StoneCount} | {l.minMoves} | {l.maxMoves} | {l.milliseconds:0} |\n");
            }
            sb.Append($"\nTempo per livello (Editor): media {levels.Average(l => l.milliseconds):0} ms, massimo {levels.Max(l => l.milliseconds):0} ms.\n");
            Directory.CreateDirectory(Path.GetDirectoryName(ChallengeDocPath));
            File.WriteAllText(ChallengeDocPath, sb.ToString(), new UTF8Encoding(false));
            return "ChameleonLevelTools: Challenge trial written to " + ChallengeDocPath + "\n" + sb;
        }
    }
}
