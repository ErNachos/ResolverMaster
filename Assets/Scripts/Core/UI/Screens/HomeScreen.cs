using ResolverMaster.Core.Audio;
using System.Collections.Generic;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ResolverMaster.Core.UI.Screens
{
    /// <summary>
    /// Home: the title on top, one big card per registered minigame (colored rounded frame, illustration, translated name) that
    /// scrolls with the finger and stops centred, the side cards peeking in smaller and fainter, the big PLAY button (opens the mode
    /// choice of the centred game; disabled for a "coming soon" game) and the round Settings button bottom left.
    /// ErNa-010: a soft gradient background with a slowly drifting pattern whose color follows the centred card (blended while
    /// scrolling, <see cref="PatternBackground"/>), and two round arrow buttons at the sides of the card instead of the dots.
    /// The last card chosen is saved (save block <c>home</c>) and shown again at start-up. Scroll and snap logic: <see cref="CardCarousel"/>.
    /// ErNa-021: a card only shows the records of its game (Challenge record and best daily streak, a dash when missing) and the whole
    /// card is the only thing to tap: it opens the mode choice (Story, Challenge, Daily challenge). No direct access to a mode in Home.
    /// </summary>
    public sealed class HomeScreen : UiScreen
    {
        public override string Id => ScreenIds.Home;

        sealed class Card
        {
            public GameInfo Game;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Decoration Peek;
            public Button Button;
            // ErNa-021: the records of the game (games with a Challenge only): Challenge record (stars) and best daily streak
            public TMPro.TextMeshProUGUI ChallengeValue, StreakValue;
            public Image ChallengeStar;
        }

        AppServices _ctx;
        RectTransform _carouselRect;
        CardCarousel _carousel;
        readonly List<Card> _cards = new List<Card>();
        PatternBackground _background;
        CarouselArrows _arrows;
        readonly List<Color> _backgroundColors = new List<Color>();
        Button _play;
        int _shownCentered = -1;
        float _velocity;
        Vector2 _dragStartLocal;
        float _lastDragX;
        float _cardHeight;

        /// <summary>ErNa-010: the base color of the background now (previews, tests).</summary>
        public Color BackgroundColor => _background.BaseColor;
        public CarouselArrows Arrows => _arrows;

        /// <summary>The card in the centre (or the one the carousel is moving to).</summary>
        public int SelectedIndex => _carousel.Target;
        public GameInfo SelectedGame => _cards.Count > 0 ? _cards[_carousel.Target].Game : null;
        public RectTransform CarouselRect => _carouselRect;

        public static HomeScreen Create(AppServices ctx, Transform parent)
        {
            var layout = ScreenLayout.Create<HomeScreen>(ctx, parent, "HomeScreen", bodyColumn: false);
            var screen = layout.Root.gameObject.AddComponent<HomeScreen>();
            screen._ctx = ctx;
            var ui = ctx.Ui;
            var s = ctx.Style;

            var title = ui.Title("Title", layout.TopBar, LocKeys.AppTitle, s.titleSize);
            UiFactory.Stretch(title.rectTransform, s.screenPadding, 0, s.screenPadding, 0);

            // ---- bottom strip: Settings (round yellow, gear, bottom left) and PLAY (centre) ----
            float strip = s.screenPadding + Mathf.Max(s.playButtonSize.y, s.homeSettingsSize);
            var settings = ui.IconButton("SettingsButton", layout.Body, "icon_settings", s.homeSettingsSize, 0, yellow: true);
            UiFactory.Place((RectTransform)settings.transform, 0, 0, new Vector2(s.homeSettingsSize, s.homeSettingsSize),
                new Vector2(s.screenPadding, s.screenPadding + (s.playButtonSize.y - s.homeSettingsSize) / 2f));
            settings.onClick.AddListener(() => ctx.Screens.Push(ScreenIds.Settings));
            // ErNa-019: "How to play" (introduction to the modes): small, round, cream (neutral), bottom right, on the line of Settings;
            // it never draws the eye away from PLAY or the Challenge
            float help = s.iconButtonSize;
            var howTo = ui.IconButton("HowToPlay", layout.Body, "how_to_play", help, s.iconInButton);
            UiFactory.Place((RectTransform)howTo.transform, 1, 0, new Vector2(help, help),
                new Vector2(-s.screenPadding, s.screenPadding + (s.playButtonSize.y - help) / 2f));
            var howIcon = howTo.transform.Find("Icon");
            if (howIcon != null) howIcon.GetComponent<Image>().color = s.icon;
            howTo.onClick.AddListener(() => TutorialScreen.OpenIntro(ctx));

            screen._play = ui.PrimaryButton("PlayButton", layout.Body, LocKeys.HomePlay, out var playLabel);
            playLabel.fontSize = playLabel.fontSizeMax = s.playTextSize;
            UiFactory.Place((RectTransform)screen._play.transform, 0.5f, 0, s.playButtonSize, new Vector2(0, s.screenPadding));
            screen._play.onClick.AddListener(screen.Play);

            // ---- ErNa-010: the background (gradient + drifting pattern), its color follows the centred card ----
            screen._background = PatternBackground.Create(layout.Root);

            // ---- carousel: takes the drags; cards are children ----
            screen._carouselRect = ui.Rect("Carousel", layout.Body);
            UiFactory.Stretch(screen._carouselRect, 0, strip + s.spacing, 0, 0);
            var hit = screen._carouselRect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;   // a drag anywhere in the band moves the cards
            screen._carouselRect.gameObject.AddComponent<CarouselDragRelay>().Target = screen;

            var games = ctx.Games.Games;
            screen._carousel = new CardCarousel(games.Count, s.homeCardStep);
            for (int i = 0; i < games.Count; i++)
            {
                screen._cards.Add(screen.CreateCard(games[i], i));
                screen._backgroundColors.Add(games[i].BackgroundColor.a > 0f ? games[i].BackgroundColor : s.background);
            }
            // ---- ErNa-010: round arrows at the sides of the centred card (over the peeking side cards), in a band like the carousel ----
            var band = ui.Rect("Arrows", layout.Body);
            UiFactory.Stretch(band, 0, strip + s.spacing, 0, 0);
            screen._arrows = new CarouselArrows(ctx, band, () => screen.StepCard(-1), () => screen.StepCard(1));
            float edge = s.homeArrowInset;
            screen._arrows.Place(new Vector2(0, 0.5f), new Vector2(edge, 0), new Vector2(1, 0.5f), new Vector2(-edge, 0), s.iconButtonSize);
            screen._carousel.JumpTo(HomeSelection.IndexOf(games, ctx.Data.home.selectedGame));
            screen.RefreshRecords();
            screen.Refit();
            return screen;
        }

        Card CreateCard(GameInfo game, int index)
        {
            var ui = _ctx.Ui;
            var s = _ctx.Style;
            bool soon = game.Availability == GameAvailability.ComingSoon;
            var c = new Card { Game = game };
            var frameColor = soon ? Color.Lerp(game.CardColor, s.disabledTint, s.comingSoonDim) : game.CardColor;
            c.Button = ui.CardButton("Card_" + game.Id, _carouselRect, frameColor);
            c.Rect = (RectTransform)c.Button.transform;
            UiFactory.Place(c.Rect, 0.5f, 0.5f, s.homeCardSize, Vector2.zero);
            c.Group = c.Button.gameObject.AddComponent<CanvasGroup>();
            c.Peek = c.Button.gameObject.AddComponent<Decoration>();
            c.Peek.mayLeaveScreen = true;
            c.Button.onClick.AddListener(() => OnCardTapped(index));

            // illustration area: a cream Gemini window with the image of the game, or a placeholder (the game icon)
            float inset = s.homeCardInset;
            var art = ui.Panel("Art", c.Rect);
            if (soon) art.color = s.disabledTint;
            UiFactory.Stretch(art.rectTransform, inset, s.homeCardNameHeight + s.cardDepth, inset, inset);
            var sprite = _ctx.Cards != null && !string.IsNullOrEmpty(game.CardImage) ? _ctx.Cards.Get(game.CardImage) : null;
            if (sprite != null)
            {
                var img = ui.Image("Illustration", art.transform, sprite, soon ? s.disabledTint : Color.white);
                img.preserveAspect = true;
                // inside the inner frame line of the window (a "coming soon" card, or one with a Challenge, keeps the bottom free)
                UiFactory.Stretch(img.rectTransform, 40, soon ? 210 : HasChallenge(game) ? RecordsTop + 24 : 44, 40, 40);
            }
            else
            {
                // placeholder: the game icon (in the upper half when the lock and the badge take the lower one)
                var icon = ui.MaskIcon("Placeholder", art.transform, game.IconName, 300, s.icon);
                icon.color = new Color(s.icon.r, s.icon.g, s.icon.b, soon ? 0.35f : 0.8f);
                UiFactory.Place(icon.rectTransform, 0.5f, 0.5f, new Vector2(300, 300), new Vector2(0, soon ? 190 : s.cardDepth / 2f));
            }

            var name = ui.Title("Name", c.Rect, game.NameKey, s.homeCardNameSize);
            UiFactory.Stretch(name.rectTransform, inset, s.cardDepth + 8, inset, 0);
            name.rectTransform.anchorMax = new Vector2(1, 0);
            name.rectTransform.offsetMax = new Vector2(-inset, s.cardDepth + s.homeCardNameHeight);

            if (!soon && HasChallenge(game)) CreateRecords(c, art.transform);

            if (soon)
            {
                // the "Coming soon" badge with the Gemini lock, under the illustration
                var badge = ui.Image("Badge", art.transform, s.circleSprite, s.surface);
                UiFactory.Place(badge.rectTransform, 0.5f, 0, new Vector2(540, 116), new Vector2(0, 66));
                var lockIcon = ui.Icon("Lock", badge.transform, "icon_lock", 84);
                UiFactory.Place(lockIcon.rectTransform, 0, 0.5f, new Vector2(84, 84), new Vector2(30, 0));
                var text = ui.Label("Status", badge.transform, LocKeys.GameComingSoon, s.bodySize, s.text, TextAnchor.MiddleCenter, bold: true);
                UiFactory.Stretch(text.rectTransform, 30 + 84 + 12, 4, 30, 4);
                UiFactory.AutoSize(text, s.smallSize);
            }
            return c;
        }

        /// <summary>ErNa-021: the two record rows at the bottom of the illustration window (height of a row, gap, bottom margin).</summary>
        const float RecordRow = 104, RecordGap = 16, RecordBottom = 48;
        const float RecordsTop = RecordBottom + 2 * RecordRow + RecordGap;

        /// <summary>
        /// ErNa-021: the records of a card, information only (nothing to tap: a tap goes to the card): a cream pill with the trophy,
        /// "Challenge record" and the stars of the best run; under it the flame, "Best streak" and the longest daily streak. A dash when
        /// the game has no record yet.
        /// </summary>
        void CreateRecords(Card c, Transform art)
        {
            var s = _ctx.Style;
            float upper = RecordBottom + RecordRow + RecordGap;
            c.ChallengeValue = RecordRowOf(art, "ChallengeRecord", upper, LocKeys.HomeRecordChallenge, out var challengeRow);
            var trophy = _ctx.Ui.Icon("Trophy", challengeRow, "icon_trophy", 76);
            UiFactory.Place(trophy.rectTransform, 0, 0.5f, new Vector2(76, 76), new Vector2(RecordPad, 2));
            c.ChallengeStar = _ctx.Ui.Image("Star", challengeRow, s.starFull, Color.white);
            c.ChallengeStar.preserveAspect = true;
            UiFactory.Place(c.ChallengeStar.rectTransform, 1, 0.5f, new Vector2(RecordStar, RecordStar), new Vector2(-RecordPad, 2));
            c.StreakValue = RecordRowOf(art, "StreakRecord", RecordBottom, LocKeys.HomeRecordStreak, out var streakRow);
            var flame = _ctx.Ui.MaskIcon("Streak", streakRow, "streak", 64, s.offMark);
            UiFactory.Place(flame.rectTransform, 0, 0.5f, new Vector2(64, 64), new Vector2(RecordPad + 6, 4));
        }

        const float RecordWidth = 600, RecordPad = 24, RecordIcon = 76, RecordStar = 56, RecordValueWidth = 96;

        /// <summary>One record row: a cream pill (not a button), its label on the left and its value on the right (before the star slot).</summary>
        TMPro.TextMeshProUGUI RecordRowOf(Transform art, string name, float bottom, string labelKey, out Transform row)
        {
            var ui = _ctx.Ui;
            var s = _ctx.Style;
            var pill = ui.Image(name, art, s.circleSprite, s.surface);
            pill.raycastTarget = false;
            UiFactory.Place(pill.rectTransform, 0.5f, 0, new Vector2(RecordWidth, RecordRow), new Vector2(0, bottom));
            row = pill.transform;
            float left = RecordPad + RecordIcon + 14, right = RecordPad + RecordStar + 8 + RecordValueWidth;
            var label = ui.Label("Label", row, labelKey, s.smallSize, s.text, TextAnchor.MiddleLeft, bold: true);
            UiFactory.Stretch(label.rectTransform, left, 6, right, 4);
            UiFactory.AutoSize(label, s.smallSize * 0.75f);
            var value = ui.Label("Value", row, null, s.bodySize, s.text, TextAnchor.MiddleRight, bold: true);
            var rt = value.rectTransform;
            rt.anchorMin = new Vector2(1, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-right, 6);
            rt.offsetMax = new Vector2(-(RecordPad + RecordStar + 8), -4);
            UiFactory.AutoSize(value, s.smallSize);
            foreach (var g in row.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            return value;
        }

        // ------------------------------------------------------------------ input

        /// <summary>On the carousel band: drags that start on a card bubble up to it (cards are buttons, which take only taps).</summary>
        sealed class CarouselDragRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public HomeScreen Target;
            public void OnBeginDrag(PointerEventData e) => Target.OnBeginDrag(e);
            public void OnDrag(PointerEventData e) => Target.OnDrag(e);
            public void OnEndDrag(PointerEventData e) => Target.OnEndDrag(e);
        }

        bool LocalPoint(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_carouselRect, e.position, e.pressEventCamera, out local);

        void OnBeginDrag(PointerEventData e)
        {
            if (!LocalPoint(e, out _dragStartLocal)) return;
            _lastDragX = _dragStartLocal.x;
            _velocity = 0f;
            _carousel.BeginDrag();
        }

        void OnDrag(PointerEventData e)
        {
            if (!_carousel.Dragging || !LocalPoint(e, out var p)) return;
            float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
            _velocity = Mathf.Lerp(_velocity, (p.x - _lastDragX) / dt, 0.5f);
            _lastDragX = p.x;
            _carousel.Drag(p.x - _dragStartLocal.x);
        }

        void OnEndDrag(PointerEventData e)
        {
            if (!_carousel.Dragging) return;
            _carousel.EndDrag(_velocity, _ctx.Style.homeFlickTime);
        }

        void OnCardTapped(int index)
        {
            if (index != _carousel.Target) _carousel.MoveTo(index);
            else Play();
        }

        bool HasChallenge(GameInfo game) => ChallengeLauncher.HasChallenge(_ctx.Games.FindModule(game.Id));

        /// <summary>ErNa-021: the records of every card with a Challenge (after a run or a daily challenge they change).</summary>
        void RefreshRecords()
        {
            foreach (var c in _cards)
            {
                if (c.ChallengeValue == null) continue;
                c.ChallengeValue.text = HomeRecords.Challenge(_ctx.Data.challenge, c.Game.Id);
                c.ChallengeStar.enabled = c.ChallengeValue.text != HomeRecords.Missing;
                c.StreakValue.text = HomeRecords.BestStreak(_ctx.Data.challenge, c.Game.Id);
            }
        }

        /// <summary>Tests: the card (the only button) of a game, and the record texts it shows.</summary>
        public Button CardOf(string gameId) => _cards.Find(c => c.Game.Id == gameId)?.Button;
        public string ChallengeRecordText(string gameId) => _cards.Find(c => c.Game.Id == gameId)?.ChallengeValue?.text;
        public string StreakRecordText(string gameId) => _cards.Find(c => c.Game.Id == gameId)?.StreakValue?.text;

        /// <summary>ErNa-010: an arrow: the previous or the next card (the finger still scrolls).</summary>
        void StepCard(int delta)
        {
            int target = Mathf.Clamp(_carousel.Target + delta, 0, _cards.Count - 1);
            if (target != _carousel.Target) _carousel.MoveTo(target);
            ApplyPositions();
        }

        void Play()
        {
            var game = SelectedGame;
            if (game == null || game.Availability != GameAvailability.Available || !_carousel.Resting) return;
            _ctx.Screens.Get<ModeSelectScreen>(ScreenIds.ModeSelect).SetGame(game);
            _ctx.Screens.Push(ScreenIds.ModeSelect);
        }

        // ------------------------------------------------------------------ layout

        /// <summary>Shows card <paramref name="index"/> centred at once (previews).</summary>
        public void ShowCard(int index)
        {
            _carousel.JumpTo(index);
            Refit();
        }

        /// <summary>Card height from the carousel band (taller phones get taller cards), then every card placed.</summary>
        public void Refit()
        {
            var s = _ctx.Style;
            float band = _carouselRect.rect.height;
            float h = band > 0 ? Mathf.Clamp(band - 2 * s.spacing, s.homeCardSize.y * 0.8f, s.homeCardSize.y * 1.25f) : s.homeCardSize.y;
            if (!Mathf.Approximately(h, _cardHeight))
            {
                _cardHeight = h;
                foreach (var c in _cards) c.Rect.sizeDelta = new Vector2(s.homeCardSize.x, h);
            }
            ApplyPositions();
        }

        void ApplyPositions()
        {
            var s = _ctx.Style;
            int centered = _carousel.Centered;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                float d = _carousel.Distance(i);
                c.Rect.anchoredPosition = new Vector2(_carousel.Offset(i), 0);
                float scale = Mathf.Lerp(1f, s.homeSideScale, d);
                c.Rect.localScale = new Vector3(scale, scale, 1f);
                c.Group.alpha = Mathf.Lerp(1f, s.homeSideAlpha, d);
                c.Peek.enabled = d > 0.01f;
            }
            if (_cards.Count > 0) _cards[centered].Rect.SetAsLastSibling();
            if (centered != _shownCentered)
            {
                if (_shownCentered >= 0) GameAudio.Play(AudioEvents.UiSwipe);
                ShowSelection(centered);
            }
            _arrows.Refresh(_carousel.Target, _cards.Count);
            _background.SetColor(BackgroundColors.At(_backgroundColors, _carousel.Position));
        }

        /// <summary>PLAY follows the centred card.</summary>
        void ShowSelection(int centered)
        {
            _shownCentered = centered;
            bool available = _cards.Count > 0 && _cards[centered].Game.Availability == GameAvailability.Available;
            UiFactory.SetInteractable(_play, available);
        }

        void SaveSelection()
        {
            var game = SelectedGame;
            if (game == null || _ctx.Data.home.selectedGame == game.Id) return;
            _ctx.Data.home.selectedGame = game.Id;
            _ctx.Save();
        }

        public override string MusicGame => "";

        public override void OnShow()
        {
            RefreshRecords();
            Refit();
        }

        void Update()
        {
            bool moving = _carousel.Tick(Time.unscaledDeltaTime, _ctx.Style.homeSnapTime);
            if (moving || _carousel.Dragging) ApplyPositions();
            if (_carousel.Resting) SaveSelection();
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(_carouselRect.rect.height, _lastBand))
            {
                _lastBand = _carouselRect.rect.height;
                Refit();
            }
        }

        float _lastBand = -1f;
    }
}
