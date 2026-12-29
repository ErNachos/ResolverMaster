using System;
using System.IO;
using System.Text.RegularExpressions;
using ResolverMaster.Core.Ads;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.UI;
using UnityEditor;

namespace ResolverMaster.Editor.Validation
{
    /// <summary>
    /// ErNa-020: no rewarded ad without the confirmation popup. Outside Core/Ads no code calls the ad service's Show directly (only
    /// <see cref="RewardedAdGate.Request"/>, which opens the popup first); the game screen asks the gate for every use; every use has its
    /// title and sentence in every language, and its icon exists.
    /// </summary>
    public sealed class RewardedGateCheck : IValidationCheck
    {
        public string Name => "RewardedGate";

        /// <summary>A Show call on something named like an ad service (Ads, _ads, adService, adController...).</summary>
        public static readonly Regex DirectShow = new Regex(@"\b\w*(?:ads|adservice|adcontroller|rewardedad|runtime\.controller)\s*\??\.\s*Show\s*\(", RegexOptions.IgnoreCase);

        const string ScriptsRoot = "Assets/Scripts";
        const string AdsFolder = "Assets/Scripts/Core/Ads/";
        const string GameScreenFile = "Assets/Scripts/Core/UI/Screens/GameScreen.cs";

        public void Run(ValidationReport report)
        {
            foreach (var file in Directory.GetFiles(ScriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (path.StartsWith(AdsFolder, StringComparison.OrdinalIgnoreCase)) continue;
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string code = StripComment(lines[i]);
                    if (DirectShow.IsMatch(code))
                        report.Error($"{path}:{i + 1}: a rewarded ad started without the confirmation popup (use ctx.RewardedGate.Request)");
                }
            }

            if (!File.Exists(GameScreenFile)) report.Error($"{GameScreenFile} missing");
            else
            {
                string screen = File.ReadAllText(GameScreenFile);
                if (!screen.Contains("RewardedGate.Request(")) report.Error("GameScreen never asks the confirmation popup");
                foreach (var use in RewardedAdUses.All)
                    if (!screen.Contains("RewardedAdUse." + use)) report.Error($"GameScreen: no request for the use '{use}'");
            }

            var loc = LocalizationLoader.Load(Language.English);
            foreach (var lang in LanguageCodes.All)
            {
                foreach (var key in new[] { LocKeys.AdConfirmWatch, LocKeys.AdConfirmCancel })
                    CheckKey(report, loc, lang, key, "popup buttons");
                foreach (var use in RewardedAdUses.All)
                {
                    CheckKey(report, loc, lang, RewardedAdUses.TitleKey(use), use.ToString());
                    CheckKey(report, loc, lang, RewardedAdUses.TextKey(use), use.ToString());
                }
            }

            var icons = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.IconLibraryPath);
            if (icons == null) report.Error("IconLibrary missing (Resolver Master > Setup > Apply All)");
            else
            {
                foreach (var use in RewardedAdUses.All)
                    if (icons.Get(RewardedAdUses.Icon(use)) == null) report.Error($"popup icon '{RewardedAdUses.Icon(use)}' ({use}) not in the IconLibrary");
                if (icons.Get("ad_video") == null) report.Error("popup icon 'ad_video' not in the IconLibrary");
            }
        }

        static void CheckKey(ValidationReport report, Localizer loc, Language lang, string key, string what)
        {
            if (!loc.Has(lang, key) || string.IsNullOrWhiteSpace(loc.Table(lang).TryGet(key, out var text) ? text : null))
                report.Error($"popup text '{key}' ({what}) missing or empty in '{LanguageCodes.ToCode(lang)}'");
        }

        /// <summary>The code part of a line (a // comment never counts).</summary>
        static string StripComment(string line)
        {
            int i = line.IndexOf("//", StringComparison.Ordinal);
            return i >= 0 ? line.Substring(0, i) : line;
        }
    }
}
