using System;
using System.IO;
using System.Text.RegularExpressions;

namespace ResolverMaster.Editor.Validation
{
    /// <summary>
    /// CM-002: an ad only ever starts because the player asked for it. The one ad format of the app is the rewarded ad (popup first, see
    /// <see cref="RewardedGateCheck"/>): interstitials, banners, app-open, rewarded-interstitial and native ads are errors.
    /// </summary>
    public sealed class AdFormatCheck : IValidationCheck
    {
        public string Name => "AdFormats";

        public static readonly Regex Forbidden = new Regex(
            @"\b(InterstitialAd|BannerView|AppOpenAd|RewardedInterstitialAd|NativeAd|NativeOverlayAd|AdManagerInterstitialAd|AdManagerBannerView)\b");

        public void Run(ValidationReport report)
        {
            foreach (var file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (path.EndsWith("/AdFormatChecks.cs", StringComparison.Ordinal) || path.Contains("/Tests/")) continue;
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    int comment = lines[i].IndexOf("//", StringComparison.Ordinal);
                    var match = Forbidden.Match(comment >= 0 ? lines[i].Substring(0, comment) : lines[i]);
                    if (match.Success) report.Error($"{path}:{i + 1}: ad format '{match.Value}' is not allowed (rewarded ads only, on request)");
                }
            }
        }
    }
}
