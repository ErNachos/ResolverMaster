using System;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ResolverMaster.Core.UI.Screens
{
    /// <summary>
    /// Settings, in one cream Gemini window: language (globe, Italiano / English pills: the selected one green), sound (round button
    /// with the "sound on" or "sound off" icon) and vibration (round button with its icon, faded and crossed by a small X drawn by
    /// code when off). Every change is saved at once. ErNa-013: under the window "Privacy options" (opens the consent choices),
    /// visible only when the consent SDK says it is required.
    /// </summary>
    public sealed class SettingsScreen : UiScreen
    {
        public override string Id => ScreenIds.Settings;

        AppServices _ctx;
        readonly (Language lang, Button button, TextMeshProUGUI label)[] _languages = new (Language, Button, TextMeshProUGUI)[LanguageCodes.All.Length];
        Action _refreshToggles;
        Button _privacy;
        DialogPanel _denied;

        public static SettingsScreen Create(AppServices ctx, Transform parent)
        {
            var layout = ScreenLayout.Create<SettingsScreen>(ctx, parent, "SettingsScreen");
            var screen = layout.Root.gameObject.AddComponent<SettingsScreen>();
            screen._ctx = ctx;
            var ui = ctx.Ui;
            var s = ctx.Style;

            ScreenLayout.TopBarButton(ctx, layout.TopBar, "icon_back", left: true).onClick.AddListener(() => ctx.Screens.Back());
            ScreenLayout.TopBarTitle(ctx, layout.TopBar, LocKeys.SettingsTitle, s.headerSize);

            const int padX = 56, padTop = 48, padBottom = 56;
            var card = ui.Panel("SettingsCard", layout.Body);
            ui.Column(card.rectTransform, 24, new RectOffset(padX, padX, padTop, padBottom));
            // header row, pills, gap, music row, effects row, vibration row, reminder row: 7 spacings of 24
            UiFactory.Layout(card, preferredHeight: padTop + s.rowHeight * 5 + s.buttonHeight + 24 + 7 * 24 + padBottom);

            // ---- language: globe + label, then the two pills ----
            CreateRowHeader(ctx, card.transform, "icon_language", LocKeys.SettingsLanguage);
            var seg = ui.Rect("Languages", card.transform);
            UiFactory.Layout(seg, preferredHeight: s.buttonHeight);
            ui.Row(seg, 28);
            for (int i = 0; i < LanguageCodes.All.Length; i++)
            {
                var lang = LanguageCodes.All[i];
                var b = ui.SecondaryButton("Lang_" + LanguageCodes.ToCode(lang), seg, LocKeys.LanguageName(lang), out var label);
                b.onClick.AddListener(() => screen.SelectLanguage(lang));
                screen._languages[i] = (lang, b, label);
            }
            var gap = ui.Rect("Gap", card.transform);
            UiFactory.Layout(gap, preferredHeight: 24);

            // ---- music, effects (ErNa-010: two switches) and vibration: label on the left, round toggle on the right ----
            var music = CreateToggleRow(ctx, card.transform, "Music", LocKeys.SettingsMusic,
                () => ctx.Data.settings.music, v => ctx.Data.settings.music = v, "icon_sound_on", "icon_sound_off", false);
            var sound = CreateToggleRow(ctx, card.transform, "Sound", LocKeys.SettingsSound,
                () => ctx.Data.settings.sound, v => ctx.Data.settings.sound = v, "icon_sound_on", "icon_sound_off", false);
            var vibration = CreateToggleRow(ctx, card.transform, "Vibration", LocKeys.SettingsVibration,
                () => ctx.Data.settings.vibration, v => ctx.Data.settings.vibration = v, "icon_vibration", "icon_vibration", true);
            // CM-002: the daily challenge reminder (off until the player agrees; the system permission is asked when switched on)
            var reminder = CreateToggleRow(ctx, card.transform, "Reminder", LocKeys.SettingsReminder,
                () => ctx.Reminder?.IsOn ?? ctx.Data.settings.reminder, screen.SetReminder, "notifications", "notifications", true,
                s.icon);
            screen._refreshToggles = () => { music(); sound(); vibration(); reminder(); };

            // ErNa-019: the introduction to the modes again (it never resets the games' data)
            var review = ui.SecondaryButton("ReviewTutorial", layout.Body, LocKeys.TutorialReview, out _);
            UiFactory.Layout((RectTransform)review.transform, preferredHeight: s.buttonHeight);
            review.onClick.AddListener(() => TutorialScreen.OpenIntro(ctx));

            var policy = ui.SecondaryButton("PrivacyPolicy", layout.Body, PrivacyPolicy.Key, out _);
            UiFactory.Layout((RectTransform)policy.transform, preferredHeight: s.buttonHeight);
            policy.onClick.AddListener(() => Application.OpenURL(PrivacyPolicy.Url(ctx.Loc.Current)));

            // ---- ErNa-013: privacy options (UMP), below the window ----
            screen._privacy = ui.SecondaryButton("PrivacyOptions", layout.Body, LocKeys.SettingsPrivacy, out _);
            UiFactory.Layout((RectTransform)screen._privacy.transform, preferredHeight: s.buttonHeight);
            screen._privacy.onClick.AddListener(screen.OpenPrivacyOptions);
            if (ctx.Consent != null) ctx.Consent.Changed += () => { if (screen != null) screen.RefreshPrivacy(); };
            screen.RefreshPrivacy();
            screen._denied = new DialogPanel(ctx, layout.Root, "ReminderDenied", LocKeys.ReminderDeniedTitle, 2, null, LocKeys.CommonOk);
            return screen;
        }

        static RectTransform CreateRowHeader(AppServices ctx, Transform parent, string iconName, string key)
        {
            var ui = ctx.Ui;
            var s = ctx.Style;
            var row = ui.Rect("Row_" + key, parent);
            UiFactory.Layout(row, preferredHeight: s.rowHeight);
            if (iconName != null)
            {
                var icon = ui.Icon("Icon", row, iconName, s.rowIconSize);
                UiFactory.Place(icon.rectTransform, 0, 0.5f, new Vector2(s.rowIconSize, s.rowIconSize), Vector2.zero);
            }
            var label = ui.Label("Label", row, key, s.headerSize, s.text, TextAnchor.MiddleLeft, bold: true);
            UiFactory.Stretch(label.rectTransform, iconName != null ? s.rowIconSize + 32 : 0, 0, 0, 0);
            return row;
        }

        /// <returns>The refresh action of the row (icon from the save data).</returns>
        static Action CreateToggleRow(AppServices ctx, Transform parent, string name, string key, Func<bool> get, Action<bool> set,
            string onIcon, string offIcon, bool crossWhenOff, Color? tint = null)
        {
            var ui = ctx.Ui;
            var s = ctx.Style;
            var row = CreateRowHeader(ctx, parent, null, key);
            ((RectTransform)row.Find("Label")).offsetMax = new Vector2(-(s.rowHeight + 24), 0);   // leave room for the round button
            UiFactory.AutoSize(row.Find("Label").GetComponent<TextMeshProUGUI>(), s.bodySize);
            var toggle = ui.IconButton("Toggle", row, onIcon, s.rowHeight, s.rowHeight * 0.58f);
            toggle.name = name + "Toggle";
            UiFactory.Place((RectTransform)toggle.transform, 1, 0.5f, new Vector2(s.rowHeight, s.rowHeight), Vector2.zero);
            var icon = toggle.transform.Find("Icon").GetComponent<Image>();

            // the small X of a switched-off toggle: two short red bars drawn by code, on the lower right of the icon
            RectTransform cross = null;
            if (crossWhenOff)
            {
                cross = ui.Rect("OffMark", toggle.transform);
                float mark = s.rowHeight * 0.34f;
                UiFactory.Place(cross, 0.5f, 0.5f, new Vector2(mark, mark), new Vector2(s.rowHeight * 0.24f, -s.rowHeight * 0.2f));
                for (int k = 0; k < 2; k++)
                {
                    var bar = ui.Image("Bar" + (k + 1), cross, s.circleSprite, s.offMark);
                    UiFactory.Place(bar.rectTransform, 0.5f, 0.5f, new Vector2(mark * 1.2f, mark * 0.34f), Vector2.zero);
                    bar.rectTransform.localRotation = Quaternion.Euler(0, 0, k == 0 ? 45 : -45);
                    bar.gameObject.AddComponent<Decoration>();   // the two bars cross on purpose
                }
                cross.gameObject.AddComponent<Decoration>();
            }

            void Refresh()
            {
                bool on = get();
                icon.sprite = ctx.Icons.Get(on ? onIcon : offIcon);
                var color = tint ?? Color.white;
                if (!on && crossWhenOff) color.a *= 0.45f;
                icon.color = color;
                if (cross != null) cross.gameObject.SetActive(!on);
            }
            toggle.onClick.AddListener(() =>
            {
                set(!get());
                ctx.Save();
                Refresh();
            });
            Refresh();
            return Refresh;
        }

        /// <summary>CM-002: the reminder switch. On = the system permission first; refused = a short explanation.</summary>
        void SetReminder(bool on)
        {
            if (_ctx.Reminder == null) return;
            if (!on) _ctx.Reminder.Disable();
            else _ctx.Reminder.Enable(granted =>
            {
                if (this == null) return;
                _refreshToggles?.Invoke();
                if (!granted) ShowReminderDenied();
            });
        }

        /// <summary>CM-002: notifications refused in Android (also used by the previews).</summary>
        public void ShowReminderDenied()
        {
            _denied.SetLine(0, _ctx.Loc.Get(LocKeys.ReminderDenied1));
            _denied.SetLine(1, _ctx.Loc.Get(LocKeys.ReminderDenied2));
            _denied.Show(_denied.Hide, null);
        }

        public override bool HandleBack()
        {
            if (!_denied.Visible) return false;
            _denied.Hide();
            return true;
        }

        void SelectLanguage(Language language)
        {
            _ctx.Data.settings.language = LanguageCodes.ToCode(language);
            _ctx.Loc.SetLanguage(language);
            _ctx.Save();
            _ctx.Reminder?.Refresh();   // CM-002: the scheduled texts follow the language
            RefreshLanguages();
        }

        void RefreshLanguages()
        {
            foreach (var (lang, button, label) in _languages) _ctx.Ui.SetGreen(button, label, lang == _ctx.Loc.Current);
        }

        void OpenPrivacyOptions()
        {
            if (_ctx.Consent == null || !_ctx.Consent.PrivacyOptionsRequired) return;
            UiFactory.SetInteractable(_privacy, false);
            _ctx.Consent.ShowPrivacyOptions(() =>
            {
                if (this == null) return;
                UiFactory.SetInteractable(_privacy, true);
                RefreshPrivacy();
            });
        }

        /// <summary>The button exists only when the SDK requires it (never in the Editor: no consent service).</summary>
        void RefreshPrivacy() => _privacy.gameObject.SetActive(ForcePrivacyButton || (_ctx.Consent != null && _ctx.Consent.PrivacyOptionsRequired));

        /// <summary>Previews: the button visible as on a phone in the EEA.</summary>
        public static bool ForcePrivacyButton;

        public override void OnShow()
        {
            _denied.Hide();
            RefreshLanguages();
            _refreshToggles?.Invoke();
            RefreshPrivacy();
        }
    }
}
