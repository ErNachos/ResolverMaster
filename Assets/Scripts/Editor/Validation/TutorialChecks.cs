using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Guide;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.UI;
using ResolverMaster.Core.UI.Screens;
using UnityEditor;

namespace ResolverMaster.Editor.Validation
{
    /// <summary>
    /// ErNa-019: the tutorials. The introduction to the modes has 4-5 pages, the guide of every game 2-3; every text key (titles, lines,
    /// captions) exists in every language and is not empty; the numbers of a line are known names (<see cref="GuideNumbers"/>, taken from
    /// the code) and match the {0}, {1}... of the text in every language; every drawing is found (Core or the game).
    /// </summary>
    public sealed class TutorialCheck : IValidationCheck
    {
        public string Name => "Tutorial";

        public void Run(ValidationReport report)
        {
            var loc = LocalizationLoader.Load(Language.English);
            var registry = GameRegistry.Discover();
            var ctx = new AppServices
            {
                Loc = loc,
                Style = AssetDatabase.LoadAssetAtPath<UiKitStyle>(UiKitAssets.StylePath),
                Icons = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.IconLibraryPath),
                Cards = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.CardLibraryPath),
                Games = registry,
            };
            if (ctx.Style == null || ctx.Icons == null)
            {
                report.Error("Tutorial: UiKitStyle or IconLibrary missing (Resolver Master > Setup > Apply All)");
                return;
            }
            Check(report, ctx, loc, ModeGuide.Build(registry.Games), null, 4, 5);
            foreach (var module in registry.Modules)
            {
                if (module.Info.Availability != GameAvailability.Available) continue;
                if (module.Guide == null) report.Error($"{module.Info.Id}: no \"How to play\" guide (MinigameModule.Guide)");
                else Check(report, ctx, loc, module.Guide, module, 2, 3);
            }
        }

        static void Check(ValidationReport report, AppServices ctx, Localizer loc, GuideBook book, MinigameModule game, int minPages, int maxPages)
        {
            string who = $"tutorial '{book.Id}'";
            if (book.Pages.Count < minPages || book.Pages.Count > maxPages)
                report.Error($"{who}: {book.Pages.Count} pages, expected {minPages}-{maxPages}");
            foreach (var key in book.Keys().Distinct())
            foreach (var lang in LanguageCodes.All)
            {
                if (!loc.Has(lang, key)) report.Error($"{who}: key '{key}' missing in '{LanguageCodes.ToCode(lang)}'");
            }
            foreach (var page in book.Pages)
            {
                if (string.IsNullOrEmpty(page.title)) report.Error($"{who}, page '{page.id}': no title");
                if (page.lines.Length == 0) report.Error($"{who}, page '{page.id}': no text");
                foreach (var line in page.lines)
                {
                    foreach (var arg in line.args)
                        if (!GuideNumbers.TryGet(arg, null, out _)) report.Error($"{who}, page '{page.id}': unknown number '{arg}' in '{line.key}'");
                    foreach (var lang in LanguageCodes.All)
                    {
                        if (!loc.Has(lang, line.key)) continue;
                        loc.SetLanguage(lang);
                        int used = Regex.Matches(loc.Get(line.key), @"\{(\d+)\}").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value) + 1).DefaultIfEmpty(0).Max();
                        if (used != line.args.Length)
                            report.Error($"{who}, '{line.key}' ({LanguageCodes.ToCode(lang)}): the text uses {used} number(s), the page gives {line.args.Length}");
                    }
                }
                foreach (var piece in page.art)
                    if (TutorialScreen.ResolveSprite(ctx, game, piece.sprite) == null)
                        report.Error($"{who}, page '{page.id}': drawing '{piece.sprite}' not found");
            }
            loc.SetLanguage(Language.English);
        }
    }
}
