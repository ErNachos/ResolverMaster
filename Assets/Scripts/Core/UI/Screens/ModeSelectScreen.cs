using System.Collections;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ResolverMaster.Core.UI.Screens
{
    /// <summary>
    /// Mode choice for the selected minigame: the illustration of the game on top, then the Story as a cream Gemini window (round icon,
    /// name, description), the Challenge as the biggest card (ErNa-017): trophy, big title, what it is, the record (or an invitation when
    /// there is none) and the run to resume; ErNa-021: in the color of the game (its Home card color, no more a color of its own) with a
    /// very light pulse, and the daily challenge as a third cream window (today's state and the streak; disabled once today's is done).
    /// Story opens the chapter list (if the game has Story levels); Challenge (ErNa-007) resumes the run in progress or starts one
    /// (placeholder for games without a Challenge); "New run" under it while a run is in progress. Everything fits without scrolling on
    /// 9:16 to 9:21 (the illustration gets smaller when a run in progress needs the room).
    /// </summary>
    public sealed class ModeSelectScreen : UiScreen
    {
        public override string Id => ScreenIds.ModeSelect;

        AppServices _ctx;
        LocalizedText _title;
        Image _gameArt, _gameIcon;
        CanvasGroup _message;
        Coroutine _messageFade;
        // ErNa-007: the run in progress or the record, "New run" (with a confirmation)
        // ErNa-017: the Challenge card (record or invitation; the run to resume)
        Button _challengeCard;
        LayoutElement _challengeSize;
        TMPro.TextMeshProUGUI _challengeRecord, _challengeResume;
        GameObject _challengeResumeRow;
        Button _newRun;
        // ErNa-021: the daily challenge card (today's state and the streak)
        Button _daily;
        TMPro.TextMeshProUGUI _dailyState;
        DialogPanel _confirm;
        Button _howTo;
        Coroutine _autoGuide;

        public GameInfo Game { get; private set; }

        public static ModeSelectScreen Create(AppServices ctx, Transform parent)
        {
            var layout = ScreenLayout.Create<ModeSelectScreen>(ctx, parent, "ModeSelectScreen");
            var screen = layout.Root.gameObject.AddComponent<ModeSelectScreen>();
            screen._ctx = ctx;
            var ui = ctx.Ui;
            var s = ctx.Style;

            ScreenLayout.TopBarButton(ctx, layout.TopBar, "icon_back", left: true).onClick.AddListener(() => ctx.Screens.Back());
            screen._title = ScreenLayout.TopBarTitle(ctx, layout.TopBar, null, s.headerSize).gameObject.AddComponent<LocalizedText>();
            // ErNa-019: "How to play" of the game, round neutral button on the right of the top bar
            screen._howTo = ScreenLayout.TopBarButton(ctx, layout.TopBar, "how_to_play", left: false);
            screen._howTo.name = "HowToPlay";
            var howIcon = screen._howTo.transform.Find("Icon");
            if (howIcon != null) howIcon.GetComponent<Image>().color = s.icon;   // a Material mask, tinted like the other masks
            screen._howTo.onClick.AddListener(() => TutorialScreen.OpenGame(ctx, ctx.Games.FindModule(screen.Game?.Id)));

            // the game illustration (Home card image), or its icon when the image is missing
            var artRow = ui.Rect("GameArt", layout.Body);
            UiFactory.Layout(artRow, preferredHeight: s.modeArtHeight).minHeight = s.modeArtMinHeight;   // ErNa-021: gives way first
            screen._gameArt = ui.Image("Illustration", artRow, null, Color.white);
            screen._gameArt.preserveAspect = true;
            UiFactory.Stretch(screen._gameArt.rectTransform);
            screen._gameIcon = ui.MaskIcon("Icon", artRow, null, 220, s.icon);
            UiFactory.Place(screen._gameIcon.rectTransform, 0.5f, 0.5f, new Vector2(220, 220), Vector2.zero);

            ScreenLayout.Badge(ctx, layout.Body, "Choose", LocKeys.ModeTitle, s.bodySize, out var chooseBadge);
            UiFactory.Layout(chooseBadge, preferredHeight: 84);

            CreateModeCard(ctx, layout.Body, "story", true, LocKeys.ModeStory, LocKeys.ModeStoryDesc, out _).onClick.AddListener(screen.OpenStory);
            screen.CreateChallengeCard(layout.Body);
            screen._newRun = ui.SecondaryButton("NewRun", layout.Body, LocKeys.ChallengeNewRun, out _);
            UiFactory.Layout(screen._newRun, preferredHeight: s.buttonHeight);
            screen._newRun.onClick.AddListener(screen.AskNewRun);
            screen._daily = CreateModeCard(ctx, layout.Body, "icon_calendar", false, LocKeys.DailyTitle, null, out screen._dailyState);
            screen._daily.name = "Mode_daily";
            screen._daily.onClick.AddListener(screen.OpenDaily);
            screen._confirm = new DialogPanel(ctx, layout.Root, "ConfirmNewRun", LocKeys.ChallengeNewRun, 1, LocKeys.CommonNo, LocKeys.CommonYes);

            // placeholder message, hidden until a mode is tapped: over the bottom of the screen, outside the column (ErNa-017)
            var msg = ui.Panel("Message", layout.Body);
            msg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Place(msg.rectTransform, 0.5f, 0, new Vector2(s.referenceResolution.x - 2 * s.screenPadding, 200), new Vector2(0, s.screenPadding));
            msg.gameObject.AddComponent<Decoration>();   // lies over the column on purpose (only for a game without the mode)
            var text = ui.Label("Text", msg.transform, LocKeys.ModePlaceholder, s.bodySize, s.badgeText, TextAnchor.MiddleCenter);
            UiFactory.Stretch(text.rectTransform, 48, 30, 48, 24);
            screen._message = msg.gameObject.AddComponent<CanvasGroup>();
            screen._message.alpha = 0f;
            return screen;
        }

        static Button CreateModeCard(AppServices ctx, Transform parent, string iconName, bool story, string titleKey, string descKey,
            out TMPro.TextMeshProUGUI description)
        {
            var ui = ctx.Ui;
            var s = ctx.Style;
            var card = ui.PanelButton("Mode_" + (story ? "story" : "challenge"), parent);
            UiFactory.Layout(card, preferredHeight: s.modeCardHeight);
            const float pad = 44;
            var round = ui.Image("IconBg", card.transform, story ? s.roundYellow : s.roundCream, Color.white);
            round.preserveAspect = true;
            UiFactory.Place(round.rectTransform, 0, 0.5f, new Vector2(s.cardIconSize, s.cardIconSize), new Vector2(pad, 4));
            var icon = story
                ? ui.MaskIcon("Icon", round.transform, iconName, s.cardIconSize * 0.56f, s.icon)
                : ui.Icon("Icon", round.transform, iconName, s.cardIconSize * 0.62f);
            UiFactory.Place(icon.rectTransform, 0.5f, 0.5f, icon.rectTransform.sizeDelta, new Vector2(0, 4));

            float left = pad + s.cardIconSize + 36;
            var title = ui.Label("Title", card.transform, titleKey, s.headerSize, s.text, TextAnchor.LowerLeft, bold: true);
            title.rectTransform.anchorMin = new Vector2(0, 0.52f);
            title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.offsetMin = new Vector2(left, 0);
            title.rectTransform.offsetMax = new Vector2(-pad, -40);
            var desc = ui.Label("Desc", card.transform, descKey, s.smallSize, s.textMuted, TextAnchor.UpperLeft);
            desc.rectTransform.anchorMin = new Vector2(0, 0);
            desc.rectTransform.anchorMax = new Vector2(1, 0.52f);
            desc.rectTransform.offsetMin = new Vector2(left, 44);
            desc.rectTransform.offsetMax = new Vector2(-pad, -8);
            UiFactory.AutoSize(title, s.bodySize);
            UiFactory.AutoSize(desc, s.smallSize * 0.8f);
            description = desc;
            return card;
        }

        /// <summary>
        /// ErNa-017: the Challenge card, the biggest one: the trophy in a round window, the big title, what it is ("How far can you go?"),
        /// the record or an invitation, and (with a run in progress) the green "Resume: level n" row. ErNa-021: in the color of the game.
        /// </summary>
        void CreateChallengeCard(Transform parent)
        {
            var ui = _ctx.Ui;
            var s = _ctx.Style;
            var card = ui.CardButton("Mode_challenge", parent, Color.white);   // ErNa-021: the color of the game, set by SetGame
            _challengeCard = card;
            _challengeSize = UiFactory.Layout(card, preferredHeight: s.challengeCardHeight);
            card.onClick.AddListener(OpenChallenge);
            var pulse = card.gameObject.AddComponent<Pulse>();
            pulse.Amount = s.challengePulseScale;
            pulse.Period = s.challengePulsePeriod;

            const float pad = 40, top = 36;
            float face = s.cardDepth;   // the darker band at the bottom of the generated card
            var round = ui.Image("IconBg", card.transform, s.roundCream, Color.white);
            round.preserveAspect = true;
            UiFactory.Place(round.rectTransform, 0, 1, new Vector2(s.challengeIconSize, s.challengeIconSize), new Vector2(pad, -top));
            var trophy = ui.Icon("Trophy", round.transform, "icon_trophy", s.challengeIconSize * 0.66f);
            UiFactory.Place(trophy.rectTransform, 0.5f, 0.5f, trophy.rectTransform.sizeDelta, new Vector2(0, s.challengeIconSize * 0.03f));

            float left = pad + s.challengeIconSize + 32;
            var title = ui.Title("Title", card.transform, LocKeys.ModeChallenge, s.titleSize, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0, 1);
            title.rectTransform.pivot = new Vector2(0, 1);
            title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.offsetMin = new Vector2(left, -top - 116);
            title.rectTransform.offsetMax = new Vector2(-pad, -top);
            UiFactory.AutoSize(title, s.headerSize);
            var tagline = ui.Title("Tagline", card.transform, LocKeys.ModeChallengeTagline, s.bodySize, TextAnchor.UpperLeft);
            tagline.rectTransform.anchorMin = new Vector2(0, 1);
            tagline.rectTransform.anchorMax = new Vector2(1, 1);
            tagline.rectTransform.pivot = new Vector2(0, 1);
            tagline.rectTransform.offsetMin = new Vector2(left, -top - s.challengeIconSize);
            tagline.rectTransform.offsetMax = new Vector2(-pad, -top - 120);
            UiFactory.AutoSize(tagline, s.smallSize);

            // bottom rows: the record (cream pill) and, above it, the run to resume (green pill)
            var record = ui.Image("Record", card.transform, s.circleSprite, s.surface);
            UiFactory.Place(record.rectTransform, 0.5f, 0, new Vector2(0, 104), new Vector2(0, face + pad));
            record.rectTransform.anchorMin = new Vector2(0, 0);
            record.rectTransform.anchorMax = new Vector2(1, 0);
            record.rectTransform.offsetMin = new Vector2(pad, face + pad);
            record.rectTransform.offsetMax = new Vector2(-pad, face + pad + 104);
            _challengeRecord = ui.Label("Text", record.transform, null, s.bodySize, s.text, TextAnchor.MiddleCenter, bold: true);
            UiFactory.Stretch(_challengeRecord.rectTransform, 36, 6, 36, 6);
            UiFactory.AutoSize(_challengeRecord, s.smallSize * 0.85f);

            var resume = ui.Image("Resume", card.transform, s.buttonGreen, Color.white, pill: true);
            resume.rectTransform.anchorMin = new Vector2(0, 0);
            resume.rectTransform.anchorMax = new Vector2(1, 0);
            resume.rectTransform.pivot = new Vector2(0.5f, 0);
            resume.rectTransform.offsetMin = new Vector2(pad, face + pad + 104 + 20);
            resume.rectTransform.offsetMax = new Vector2(-pad, face + pad + 104 + 20 + s.challengeResumeHeight);
            _challengeResume = ui.Label("Text", resume.transform, null, s.bodySize, s.onPrimary, TextAnchor.MiddleCenter, bold: true);
            ui.SetOutlined(_challengeResume, true);
            UiFactory.Stretch(_challengeResume.rectTransform, 36, 14, 36, 4);
            UiFactory.AutoSize(_challengeResume, s.smallSize * 0.85f);
            _challengeResumeRow = resume.gameObject;
        }

        public override string MusicGame => Game != null ? Game.Id : null;

        public void SetGame(GameInfo game)
        {
            Game = game;
            _title.Bind(_ctx.Loc, game.NameKey);
            var art = _ctx.Cards != null && !string.IsNullOrEmpty(game.CardImage) ? _ctx.Cards.Get(game.CardImage) : null;
            _gameArt.sprite = art;
            _gameArt.gameObject.SetActive(art != null);
            _gameIcon.sprite = _ctx.Icons.Get(game.IconName);
            _gameIcon.gameObject.SetActive(art == null);
            ((Image)_challengeCard.targetGraphic).color = ChallengeColor(game);
            RefreshChallenge();
        }

        public override void OnShow()
        {
            if (_messageFade != null) StopCoroutine(_messageFade);
            _message.alpha = 0f;
            _confirm.Hide();
            RefreshChallenge();
            // ErNa-019: the rules of the game open by themselves the first time the player enters it (after the screen's fade)
            var module = Game != null ? _ctx.Games.FindModule(Game.Id) : null;
            _howTo.gameObject.SetActive(module?.Guide != null);
            if (_autoGuide != null) StopCoroutine(_autoGuide);
            _autoGuide = null;
            if (_ctx.AutoGuides && module?.Guide != null && ResolverMaster.Core.Guide.TutorialRules.ShouldShowGame(_ctx.Data, Game.Id))
                _autoGuide = StartCoroutine(OpenGuideSoon(module));
        }

        IEnumerator OpenGuideSoon(MinigameModule module)
        {
            for (float t = 0; t < _ctx.Style.screenFade + 0.1f; t += Time.unscaledDeltaTime) yield return null;
            _autoGuide = null;
            if (_ctx.Screens.Top == this) TutorialScreen.OpenGame(_ctx, module);
        }

        /// <summary>
        /// The Challenge card: the record of this game (or an invitation), the run to resume (and "New run" under the card); a game
        /// without a Challenge keeps the card (it shows the placeholder message when tapped).
        /// </summary>
        void RefreshChallenge()
        {
            var module = Game != null ? _ctx.Games.FindModule(Game.Id) : null;
            bool has = ChallengeLauncher.HasChallenge(module);
            var run = has ? ChallengeLauncher.ActiveRun(_ctx, module) : null;
            var record = has ? _ctx.Data.challenge.Record(module.Info.Id) : null;
            _challengeRecord.text = record != null && (record.stars > 0 || record.levels > 0)
                ? string.Format(_ctx.Loc.Get(LocKeys.ChallengeRecord), record.stars, record.levels)
                : _ctx.Loc.Get(LocKeys.ModeChallengeFirst);
            if (run != null) _challengeResume.text = string.Format(_ctx.Loc.Get(LocKeys.ModeChallengeResume), run.level, run.stars);
            _challengeResumeRow.SetActive(run != null);
            var s = _ctx.Style;
            _challengeSize.preferredHeight = _challengeSize.minHeight = s.challengeCardHeight + (run != null ? s.challengeResumeHeight + 20 : 0);
            _newRun.gameObject.SetActive(run != null);
            RefreshDaily(module, has);
        }

        /// <summary>ErNa-021: the daily challenge card: today's state and the streak; disabled once today's challenge is over.</summary>
        void RefreshDaily(MinigameModule module, bool has)
        {
            _daily.gameObject.SetActive(has);
            if (!has) return;
            var state = ChallengeLauncher.DailyStatusOf(_ctx, module, out int stars);
            string today = state == DailyStatus.ToDo ? _ctx.Loc.Get(LocKeys.DailyToDo)
                : state == DailyStatus.InProgress ? _ctx.Loc.Get(LocKeys.DailyInProgress)
                : string.Format(_ctx.Loc.Get(LocKeys.DailyDone), stars);
            var stats = _ctx.Data.challenge.Daily(module.Info.Id);
            int streak = DailyChallenge.CurrentStreak(stats, _ctx.Today), best = stats != null ? Mathf.Max(stats.bestStreak, streak) : 0;
            _dailyState.text = today + "\n" + string.Format(_ctx.Loc.Get(LocKeys.DailyStreak), streak, best);
            UiFactory.SetInteractable(_daily, state != DailyStatus.Done);
        }

        /// <summary>ErNa-021: the daily challenge of the game (starts today's, or resumes the one in progress).</summary>
        void OpenDaily()
        {
            var module = Game != null ? _ctx.Games.FindModule(Game.Id) : null;
            if (!ChallengeLauncher.HasChallenge(module))
            {
                ShowPlaceholder();
                return;
            }
            ChallengeLauncher.OpenDaily(_ctx, module);
        }

        /// <summary>
        /// ErNa-021: the color of the Challenge card of a game = its Home card color (lilac, yellow, ice blue: the theme of the game);
        /// a game without one gets the screen background.
        /// </summary>
        public static Color ChallengeColor(GameInfo game, Color fallback = default) =>
            game != null && game.CardColor.a > 0f ? game.CardColor : fallback.a > 0f ? fallback : Color.white;

        /// <summary>ErNa-021, previews and tests: the color now on the Challenge card.</summary>
        public Color ChallengeCardColor => ((Image)_challengeCard.targetGraphic).color;

        /// <summary>Previews and tests: the Challenge card.</summary>
        public RectTransform ChallengeCardRect => (RectTransform)_challengeCard.transform;

        /// <summary>Challenge: resumes the run in progress, or starts one; the placeholder for games without a Challenge.</summary>
        void OpenChallenge()
        {
            var module = Game != null ? _ctx.Games.FindModule(Game.Id) : null;
            if (!ChallengeLauncher.HasChallenge(module))
            {
                ShowPlaceholder();
                return;
            }
            ChallengeLauncher.Open(_ctx, module, forceNew: false);
        }

        /// <summary>One active run per game: a new one replaces it, after a confirmation.</summary>
        void AskNewRun()
        {
            var module = Game != null ? _ctx.Games.FindModule(Game.Id) : null;
            if (!ChallengeLauncher.HasChallenge(module)) return;
            _confirm.SetLine(0, _ctx.Loc.Get(LocKeys.ChallengeConfirmNew));
            _confirm.Show(() =>
            {
                _confirm.Hide();
                ChallengeLauncher.Open(_ctx, module, forceNew: true);
            }, () => _confirm.Hide());
        }

        /// <summary>Previews: the confirmation of a new run.</summary>
        public void ShowConfirmForPreview() => AskNewRun();

        public override bool HandleBack()
        {
            if (!_confirm.Visible) return false;
            _confirm.Hide();
            return true;
        }

        /// <summary>Story: the chapter list when the minigame has saved Story levels, otherwise the placeholder message.</summary>
        void OpenStory()
        {
            var module = Game != null ? _ctx.Games.FindModule(Game.Id) : null;
            if (module == null || module.StoryLevelCount == 0)
            {
                ShowPlaceholder();
                return;
            }
            _ctx.Screens.Get<ChapterSelectScreen>(ScreenIds.ChapterSelect).Open(module);
            _ctx.Screens.Push(ScreenIds.ChapterSelect);
        }

        void ShowPlaceholder()
        {
            if (_messageFade != null) StopCoroutine(_messageFade);
            _messageFade = StartCoroutine(FadeIn(_message, _ctx.Style.messageFade));
        }

        static IEnumerator FadeIn(CanvasGroup group, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / seconds;
                yield return null;
            }
            group.alpha = 1f;
        }
    }
}
