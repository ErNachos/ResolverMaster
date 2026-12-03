using System;
using ResolverMaster.Core.Ads;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ResolverMaster.Core.UI
{
    /// <summary>
    /// ErNa-020: the confirmation popup before every rewarded ad, one for every game, above every screen. Dim layer over the game, cream
    /// Gemini window with a small icon of the use (light bulb, arrow, restart, change level) in a yellow round badge, a title, one sentence
    /// saying what the ad gives, a big green "Watch ad" (ad icon) and a cream "Cancel" below. Cancel, Back and a tap on the dim layer all
    /// cancel. A short fade and scale-in on opening. Driven by <see cref="RewardedAdGate"/>; the buttons only have their usual click.
    /// </summary>
    public sealed class AdConfirmPanel : MonoBehaviour, IAdConfirmPresenter
    {
        const float Pad = 56, Badge = 132, TitleHeight = 84, TextHeight = 200, Gap = 24, BottomPad = 64, WatchScale = 1.15f, CancelWidth = 0.72f;
        const float AppearSeconds = 0.18f, StartScale = 0.92f;

        AppServices _ctx;
        CanvasGroup _group;
        RectTransform _window;
        Image _icon, _maskIcon;
        Action _confirm;
        Action<AdConfirmCancel> _cancel;
        float _time = -1f;

        public bool Showing => gameObject.activeSelf;
        /// <summary>The use of the open popup (texts and icon).</summary>
        public RewardedAdUse Use { get; private set; }
        public RectTransform Window => _window;
        public TextMeshProUGUI Title { get; private set; }
        public TextMeshProUGUI Text { get; private set; }
        public Button WatchButton { get; private set; }
        public Button CancelButton { get; private set; }

        public static AdConfirmPanel Create(AppServices ctx, RectTransform root)
        {
            var ui = ctx.Ui;
            var s = ctx.Style;
            // the dim layer is a button: a tap outside the window cancels
            var dim = ui.Button("AdConfirm", root, null, s.dim);
            UiFactory.Stretch((RectTransform)dim.transform);
            dim.gameObject.AddComponent<ModalOverlay>();
            var panel = dim.gameObject.AddComponent<AdConfirmPanel>();
            panel._ctx = ctx;
            panel._group = dim.gameObject.AddComponent<CanvasGroup>();
            dim.onClick.AddListener(() => panel.Cancel(AdConfirmCancel.Outside));

            float watchHeight = s.buttonHeight * WatchScale;
            float height = Pad + Badge + Gap + TitleHeight + Gap + TextHeight + Gap * 1.5f + watchHeight + Gap + s.buttonHeight + BottomPad;
            var window = ui.Panel("Window", dim.transform);
            window.raycastTarget = true;   // taps on the window never reach the dim layer
            panel._window = window.rectTransform;
            UiFactory.Place(panel._window, 0.5f, 0.5f, new Vector2(s.winPanelWidth, height), Vector2.zero);

            // the icon of the use, in a yellow round badge at the top
            var badge = ui.Picture("Badge", window.transform, s.roundYellow, Badge);
            UiFactory.Place(badge.rectTransform, 0.5f, 1, new Vector2(Badge, Badge), new Vector2(0, -Pad));
            float iconSize = Badge * 0.62f;
            panel._icon = ui.Icon("Icon", badge.transform, null, iconSize);
            UiFactory.Place(panel._icon.rectTransform, 0.5f, 0.5f, new Vector2(iconSize, iconSize), new Vector2(0, Badge * 0.025f));
            panel._maskIcon = ui.MaskIcon("MaskIcon", badge.transform, null, iconSize, s.icon);
            UiFactory.Place(panel._maskIcon.rectTransform, 0.5f, 0.5f, new Vector2(iconSize, iconSize), new Vector2(0, Badge * 0.025f));

            float top = Pad + Badge + Gap;
            panel.Title = ui.Label("Title", window.transform, null, s.headerSize, s.text, TextAnchor.MiddleCenter, bold: true);
            Top(panel.Title.rectTransform, top, TitleHeight);
            UiFactory.AutoSize(panel.Title, s.bodySize);
            top += TitleHeight + Gap;
            panel.Text = ui.Label("Text", window.transform, null, s.bodySize, s.text, TextAnchor.MiddleCenter);
            Top(panel.Text.rectTransform, top, TextHeight);
            panel.Text.enableAutoSizing = true;   // wraps, and shrinks only if a language needs more than the room
            panel.Text.fontSizeMax = s.bodySize;
            panel.Text.fontSizeMin = s.smallSize;

            // "Cancel" (cream, a little narrower) at the bottom, "Watch ad" (green, taller, ad icon) above it
            panel.CancelButton = ui.SecondaryButton("Cancel", window.transform, LocKeys.AdConfirmCancel, out _);
            var crt = (RectTransform)panel.CancelButton.transform;
            UiFactory.Place(crt, 0.5f, 0, new Vector2((s.winPanelWidth - 2 * Pad) * CancelWidth, s.buttonHeight), new Vector2(0, BottomPad));
            panel.CancelButton.onClick.AddListener(() => panel.Cancel(AdConfirmCancel.Button));

            panel.WatchButton = ui.PrimaryButton("Watch", window.transform, LocKeys.AdConfirmWatch, out var watchLabel);
            var wrt = (RectTransform)panel.WatchButton.transform;
            wrt.anchorMin = new Vector2(0, 0);
            wrt.anchorMax = new Vector2(1, 0);
            wrt.pivot = new Vector2(0.5f, 0);
            wrt.offsetMin = new Vector2(Pad, BottomPad + s.buttonHeight + Gap);
            wrt.offsetMax = new Vector2(-Pad, BottomPad + s.buttonHeight + Gap + watchHeight);
            float adIcon = watchHeight * 0.5f;
            var ad = ui.MaskIcon("Icon", panel.WatchButton.transform, "ad_video", adIcon, s.onPrimary);
            UiFactory.Place(ad.rectTransform, 0, 0.5f, new Vector2(adIcon, adIcon), new Vector2(48, 6));
            watchLabel.fontSize = watchLabel.fontSizeMax = s.headerSize;
            UiFactory.Stretch(watchLabel.rectTransform, 48 + adIcon + 12, 14, 48 + adIcon / 2f, 4);
            panel.WatchButton.onClick.AddListener(panel.Confirm);

            dim.gameObject.SetActive(false);
            return panel;
        }

        static void Top(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(Pad, -top - height);
            rt.offsetMax = new Vector2(-Pad, -top);
        }

        public void Present(RewardedAdUse use, Action confirm, Action<AdConfirmCancel> cancel)
        {
            Use = use;
            _confirm = confirm;
            _cancel = cancel;
            var loc = _ctx.Loc;
            Title.text = loc.Get(RewardedAdUses.TitleKey(use));
            Text.text = loc.Get(RewardedAdUses.TextKey(use));
            bool mask = RewardedAdUses.IconIsMask(use);
            var sprite = _ctx.Icons != null ? _ctx.Icons.Get(RewardedAdUses.Icon(use)) : null;
            _icon.gameObject.SetActive(!mask);
            _maskIcon.gameObject.SetActive(mask);
            (mask ? _maskIcon : _icon).sprite = sprite;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _time = 0f;
            Animate(0f);
        }

        /// <summary>Previews: the final state of the opening animation at once.</summary>
        public void Snap()
        {
            _time = -1f;
            Animate(1f);
        }

        /// <summary>"Watch ad": closes the popup, then the gate starts the ad (once: the callbacks are cleared first).</summary>
        public void Confirm()
        {
            if (!Showing) return;
            var cb = _confirm;
            Close();
            cb?.Invoke();
        }

        /// <summary>Cancel, Back or a tap outside: closes the popup; no ad.</summary>
        public void Cancel(AdConfirmCancel reason)
        {
            if (!Showing) return;
            var cb = _cancel;
            Close();
            cb?.Invoke(reason);
        }

        /// <summary>The Android Back button while the popup is open: the same as Cancel. False when the popup is closed.</summary>
        public bool HandleBack()
        {
            if (!Showing) return false;
            Cancel(AdConfirmCancel.Back);
            return true;
        }

        void Close()
        {
            _confirm = null;
            _cancel = null;
            _time = -1f;
            gameObject.SetActive(false);
        }

        void Animate(float t)
        {
            float k = Mathf.Clamp01(t);
            float ease = 1f - (1f - k) * (1f - k);
            _group.alpha = k;
            float scale = Mathf.Lerp(StartScale, 1f, ease);
            _window.localScale = new Vector3(scale, scale, 1f);
        }

        void Update()
        {
            if (_time < 0f) return;
            _time += Time.unscaledDeltaTime;
            float t = _time / AppearSeconds;
            Animate(t);
            if (t >= 1f) _time = -1f;
        }
    }
}
