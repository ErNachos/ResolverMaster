using System;
using ResolverMaster.Core.Localization;

namespace ResolverMaster.Core.Ads
{
    /// <summary>ErNa-020: what a rewarded ad is for (decides the texts and the icon of the confirmation popup).</summary>
    public enum RewardedAdUse
    {
        /// <summary>The light bulb (Story): one hint, counted as a move.</summary>
        Hint,
        /// <summary>"Continue" at the end of a Challenge run (the lifeline).</summary>
        Continue,
        /// <summary>"Change level" in the Challenge (0 moves).</summary>
        ChangeLevel,
        /// <summary>"Continue" at the end of the daily challenge: the same level again from the start.</summary>
        DailyContinue,
    }

    /// <summary>ErNa-020: why the confirmation popup was closed without watching the ad.</summary>
    public enum AdConfirmCancel
    {
        /// <summary>The "Cancel" button.</summary>
        Button,
        /// <summary>The Android Back button.</summary>
        Back,
        /// <summary>A tap outside the window (on the dim layer).</summary>
        Outside,
    }

    /// <summary>ErNa-020: the texts, icon and log name of every <see cref="RewardedAdUse"/>.</summary>
    public static class RewardedAdUses
    {
        public static readonly RewardedAdUse[] All = (RewardedAdUse[])Enum.GetValues(typeof(RewardedAdUse));

        /// <summary>The name in the <see cref="RewardedAdController.LogPrefix"/> lines (same names as "reward-applied use=...").</summary>
        public static string LogName(RewardedAdUse use)
        {
            switch (use)
            {
                case RewardedAdUse.Hint: return "hint";
                case RewardedAdUse.Continue: return "continue";
                case RewardedAdUse.ChangeLevel: return "change-level";
                default: return "daily-continue";
            }
        }

        public static string TitleKey(RewardedAdUse use)
        {
            switch (use)
            {
                case RewardedAdUse.Hint: return LocKeys.AdConfirmTitleHint;
                case RewardedAdUse.Continue: return LocKeys.AdConfirmTitleContinue;
                case RewardedAdUse.ChangeLevel: return LocKeys.AdConfirmTitleChange;
                default: return LocKeys.AdConfirmTitleDaily;
            }
        }

        public static string TextKey(RewardedAdUse use)
        {
            switch (use)
            {
                case RewardedAdUse.Hint: return LocKeys.AdConfirmTextHint;
                case RewardedAdUse.Continue: return LocKeys.AdConfirmTextContinue;
                case RewardedAdUse.ChangeLevel: return LocKeys.AdConfirmTextChange;
                default: return LocKeys.AdConfirmTextDaily;
            }
        }

        /// <summary>The small icon of the popup: an existing drawing (light bulb, arrow, restart) or the "change level" glyph.</summary>
        public static string Icon(RewardedAdUse use)
        {
            switch (use)
            {
                case RewardedAdUse.Hint: return "icon_help";
                case RewardedAdUse.Continue: return "icon_next";
                case RewardedAdUse.ChangeLevel: return "change_level";
                default: return "icon_restart";
            }
        }

        /// <summary>The icon is a white mask (Material glyph) to tint, not a full-color drawing.</summary>
        public static bool IconIsMask(RewardedAdUse use) => use == RewardedAdUse.ChangeLevel;
    }

    /// <summary>ErNa-020: the UI of the confirmation popup (Core <c>AdConfirmPanel</c>; a fake one in the tests).</summary>
    public interface IAdConfirmPresenter
    {
        bool Showing { get; }

        /// <summary>
        /// Opens the popup for <paramref name="use"/>. Exactly one of the callbacks runs, once: <paramref name="confirm"/> ("Watch ad")
        /// or <paramref name="cancel"/> (Cancel, Back, a tap outside).
        /// </summary>
        void Present(RewardedAdUse use, Action confirm, Action<AdConfirmCancel> cancel);
    }

    /// <summary>
    /// ErNa-020: the only way the game starts a rewarded ad. <see cref="Request"/> first opens the confirmation popup ("Watch ad" /
    /// "Cancel"); only "Watch ad" calls <see cref="IRewardedAdService.Show"/>, whose flow (reward rules, safety limits, logs) is unchanged.
    /// Cancel, Back or a tap outside: no ad, nothing consumed. No popup while an ad is on screen or a popup is already open (double tap);
    /// with no ad ready the popup is skipped and the service answers at once as before (the "not available" message), so the popup never
    /// promises an ad that is not there. The validator forbids any other call to the service's Show outside Core/Ads.
    /// </summary>
    public sealed class RewardedAdGate
    {
        readonly Func<IRewardedAdService> _ads;
        readonly IAdConfirmPresenter _presenter;
        bool _open;
        long _request;

        /// <summary>Log sink (the app: Debug.Log with <see cref="RewardedAdController.LogPrefix"/>).</summary>
        public Action<string> Diagnostic;

        /// <param name="ads">The current ad service (read at every request: tests and previews may replace it).</param>
        public RewardedAdGate(Func<IRewardedAdService> ads, IAdConfirmPresenter presenter)
        {
            _ads = ads;
            _presenter = presenter;
        }

        /// <summary>The popup is open (waiting for the player's answer).</summary>
        public bool Open => _open || (_presenter != null && _presenter.Showing);

        void Log(string message) => Diagnostic?.Invoke(message);

        /// <summary>
        /// Asks to watch an ad for <paramref name="use"/>. True when the popup opened. <paramref name="onRewarded"/> and
        /// <paramref name="onFailedOrClosed"/> are those of <see cref="IRewardedAdService.Show"/>; <paramref name="onCancelled"/> runs when the
        /// player says no (nothing else happens).
        /// </summary>
        public bool Request(RewardedAdUse use, Action onRewarded, Action onFailedOrClosed, Action onCancelled = null)
        {
            string name = RewardedAdUses.LogName(use);
            var ads = _ads?.Invoke();
            if (ads == null)
            {
                Log($"confirm-skipped use={name} reason=no-ads");
                onFailedOrClosed?.Invoke();
                return false;
            }
            if (Open)
            {
                Log($"confirm-ignored use={name} reason=already-open");
                return false;
            }
            if (ads.IsShowing)
            {
                Log($"confirm-ignored use={name} reason=ad-showing");
                return false;
            }
            if (!ads.CanShowNow)
            {
                // the existing answer, as before ErNa-020: the service shows "not available" (and loads the next ad)
                Log($"confirm-skipped use={name} reason=not-ready");
                ads.Show(onRewarded, onFailedOrClosed);
                return false;
            }
            if (_presenter == null)
            {
                Log($"confirm-skipped use={name} reason=no-popup");   // never an ad without the popup
                onCancelled?.Invoke();
                return false;
            }
            _open = true;
            long id = ++_request;
            Log($"confirm-shown use={name}");
            _presenter.Present(use, () =>
            {
                if (!_open || id != _request) return;   // a second tap on "Watch ad"
                _open = false;
                Log($"confirm-accepted use={name}");
                var current = _ads?.Invoke();
                if (current == null) onFailedOrClosed?.Invoke();
                else current.Show(onRewarded, onFailedOrClosed);
            }, reason =>
            {
                if (!_open || id != _request) return;
                _open = false;
                Log($"confirm-cancelled use={name} reason={reason.ToString().ToLowerInvariant()}");
                onCancelled?.Invoke();
            });
            return true;
        }
    }
}
