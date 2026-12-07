using System;
using System.Collections.Generic;
using System.Reflection;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Audio;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Guide;
using ResolverMaster.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ResolverMaster.Core.UI.Screens
{
    /// <summary>
    /// ErNa-019: one screen for every tutorial (Core, the same for every game): the pages of a <see cref="GuideBook"/> in a cream
    /// window (illustration made of drawings already in the app, title, a few lines), turned with a swipe or the round arrows of the
    /// app, the dots under them; "Skip" always visible on top, "Start" on the last page. Skip, Start and Back close it and count it as
    /// seen (never blocking). No ads, no new sounds (the button sounds and the swipe of the app); the music goes on.
    /// The introduction to the modes: <see cref="OpenIntro"/>; the rules of a game: <see cref="OpenGame"/>.
    /// </summary>
    public sealed class TutorialScreen : UiScreen
    {
        public override string Id => ScreenIds.Tutorial;

        const float ArtHeight = 480f, TitleHeight = 96f, DotsHeight = 64f, Pad = 48f, LineGap = 20f, LineStep = 240f;

        sealed class PageView
        {
            public InfoPage Data;
            public RectTransform Root;
            public TextMeshProUGUI Title;
            public readonly List<TextMeshProUGUI> Lines = new List<TextMeshProUGUI>();
            public readonly List<(ArtPiece data, RectTransform rect)> Pieces = new List<(ArtPiece, RectTransform)>();
        }

        AppServices _ctx;
        RectTransform _pagesArea, _dots;
        CarouselArrows _arrows;
        Button _start;
        readonly List<PageView> _pages = new List<PageView>();
        readonly List<Image> _dotImages = new List<Image>();
        GuideBook _book;
        MinigameModule _game;
        Action _onSeen;
        bool _closing;
        float _clock;

        public int PageIndex { get; private set; }
        public int PageCount => _pages.Count;
        public GuideBook Book => _book;

        public static TutorialScreen Create(AppServices ctx, Transform parent)
        {
            var layout = ScreenLayout.Create<TutorialScreen>(ctx, parent, "TutorialScreen", bodyColumn: false);
            var screen = layout.Root.gameObject.AddComponent<TutorialScreen>();
            screen._ctx = ctx;
            var ui = ctx.Ui;
            var s = ctx.Style;

            // "Skip": always visible, top right
            var skip = ui.SecondaryButton("Skip", layout.TopBar, LocKeys.TutorialSkip, out var skipLabel);
            UiFactory.Place((RectTransform)skip.transform, 1, 0.5f, new Vector2(340, s.buttonHeight), new Vector2(-s.screenPadding, 0));
            ((RectTransform)skip.transform).pivot = new Vector2(1, 0.5f);
            UiFactory.AutoSize(skipLabel, s.buttonTextSize * 0.6f);
            skip.onClick.AddListener(screen.Close);

            // the window with the pages, the dots at its bottom
            float bottomRow = s.screenPadding + s.buttonHeight + s.spacing;
            var panel = ui.Panel("Window", layout.Body);
            UiFactory.Stretch(panel.rectTransform, s.screenPadding, bottomRow, s.screenPadding, 8);
            screen._pagesArea = ui.Rect("Pages", panel.transform);
            UiFactory.Stretch(screen._pagesArea, Pad, Pad + DotsHeight, Pad, Pad);
            screen._pagesArea.gameObject.AddComponent<RectMask2D>();
            var swipe = SwipeArea.Create(screen._pagesArea, "Swipe");
            UiFactory.Stretch((RectTransform)swipe.transform);
            swipe.Swiped += dir =>
            {
                if (dir == 3) screen.Turn(1);   // a swipe to the left: the next page
                else if (dir == 1) screen.Turn(-1);
            };
            screen._dots = ui.Rect("Dots", panel.transform);
            UiFactory.Place(screen._dots, 0.5f, 0, new Vector2(600, DotsHeight), new Vector2(0, Pad));
            screen._dots.pivot = new Vector2(0.5f, 0);
            screen._dots.anchoredPosition = new Vector2(0, Pad * 0.6f);

            // bottom row: the round arrows of the app at the sides, "Start" in the middle on the last page
            var row = ui.Rect("Controls", layout.Body);
            UiFactory.Stretch(row, s.screenPadding, s.screenPadding, s.screenPadding, 0);
            row.anchorMax = new Vector2(1, 0);
            row.offsetMax = new Vector2(-s.screenPadding, s.screenPadding + s.buttonHeight);
            screen._arrows = new CarouselArrows(ctx, row, () => screen.Turn(-1), () => screen.Turn(1));
            screen._arrows.Place(new Vector2(0, 0.5f), new Vector2(s.iconButtonSize / 2f, 0), new Vector2(1, 0.5f), new Vector2(-s.iconButtonSize / 2f, 0), s.iconButtonSize);
            screen._start = ui.PrimaryButton("Start", row, LocKeys.TutorialStart, out var startLabel);
            UiFactory.Place((RectTransform)screen._start.transform, 0.5f, 0.5f, new Vector2(520, s.buttonHeight), Vector2.zero);
            UiFactory.AutoSize(startLabel, s.buttonTextSize * 0.6f);
            screen._start.onClick.AddListener(screen.Close);
            return screen;
        }

        /// <summary>The introduction to the three modes (Home "How to play", Settings "Replay tutorial", first start).</summary>
        public static void OpenIntro(AppServices ctx, bool immediate = false)
        {
            var screen = ctx.Screens.Get<TutorialScreen>(ScreenIds.Tutorial);
            if (screen == null) return;
            screen.Prepare(ModeGuide.Build(ctx.Games.Games), null, () => TutorialRules.MarkIntroSeen(ctx.Data));
            if (immediate) ctx.Screens.PushImmediate(ScreenIds.Tutorial);
            else ctx.Screens.Push(ScreenIds.Tutorial);
        }

        /// <summary>The rules of <paramref name="game"/> (mode choice "How to play", first entry in the game). False = no guide.</summary>
        public static bool OpenGame(AppServices ctx, MinigameModule game, bool immediate = false)
        {
            var screen = ctx.Screens.Get<TutorialScreen>(ScreenIds.Tutorial);
            var book = game?.Guide;
            if (screen == null || book == null || book.Pages.Count == 0) return false;
            string id = game.Info.Id;
            screen.Prepare(book, game, () => TutorialRules.MarkGameSeen(ctx.Data, id));
            if (immediate) ctx.Screens.PushImmediate(ScreenIds.Tutorial);
            else ctx.Screens.Push(ScreenIds.Tutorial);
            return true;
        }

        /// <summary>Builds the pages of <paramref name="book"/> (pieces from the Core or from <paramref name="game"/>).</summary>
        public void Prepare(GuideBook book, MinigameModule game, Action onSeen)
        {
            _book = book;
            _game = game;
            _onSeen = onSeen;
            foreach (var p in _pages) Remove(p.Root.gameObject);
            foreach (var d in _dotImages) Remove(d.gameObject);
            _pages.Clear();
            _dotImages.Clear();
            foreach (var data in book.Pages) _pages.Add(BuildPage(data));
            var s = _ctx.Style;
            float step = 44f;
            for (int i = 0; i < _pages.Count; i++)
            {
                var dot = _ctx.Ui.Image("Dot_" + i, _dots, s.circleSprite, s.textMuted);
                UiFactory.Place(dot.rectTransform, 0.5f, 0.5f, new Vector2(26, 26), new Vector2((i - (_pages.Count - 1) / 2f) * step, 0));
                _dotImages.Add(dot);
            }
            Show(0);
        }

        static void Remove(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);   // previews run in edit mode
        }

        PageView BuildPage(InfoPage data)
        {
            var ui = _ctx.Ui;
            var s = _ctx.Style;
            var page = new PageView { Data = data };
            page.Root = ui.Rect("Page_" + data.id, _pagesArea);
            UiFactory.Stretch(page.Root);

            var art = ui.Rect("Art", page.Root);
            art.anchorMin = new Vector2(0, 1);
            art.anchorMax = new Vector2(1, 1);
            art.pivot = new Vector2(0.5f, 1);
            art.offsetMin = new Vector2(0, -ArtHeight);
            art.offsetMax = Vector2.zero;
            foreach (var piece in data.art) AddPiece(page, art, piece);

            page.Title = ui.Label("Title", page.Root, null, s.headerSize, s.text, TextAnchor.MiddleCenter, bold: true);
            var trt = page.Title.rectTransform;
            trt.anchorMin = new Vector2(0, 1);
            trt.anchorMax = new Vector2(1, 1);
            trt.pivot = new Vector2(0.5f, 1);
            trt.offsetMin = new Vector2(0, -ArtHeight - TitleHeight);
            trt.offsetMax = new Vector2(0, -ArtHeight);
            UiFactory.AutoSize(page.Title, s.headerSize * 0.6f);

            // the lines share the room under the title
            var lines = ui.Rect("Lines", page.Root);
            UiFactory.Stretch(lines, 0, 0, 0, ArtHeight + TitleHeight + LineGap);
            for (int i = 0; i < data.lines.Length; i++)
            {
                var line = ui.Label("Line_" + i, lines, null, s.bodySize, s.text, TextAnchor.UpperCenter);
                line.textWrappingMode = TextWrappingModes.Normal;
                var rt = line.rectTransform;
                // stacked from the top, one block per line (3 text rows at most), the same on short and tall screens
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 1);
                rt.offsetMin = new Vector2(0, -(i + 1) * LineStep + LineGap);
                rt.offsetMax = new Vector2(0, -i * LineStep);
                // wrapped on several lines, shrunk only if a long translation does not fit its share of the window
                line.enableAutoSizing = true;
                line.fontSizeMax = s.bodySize;
                line.fontSizeMin = s.smallSize * 0.85f;
                page.Lines.Add(line);
            }
            page.Root.gameObject.SetActive(false);
            return page;
        }

        void AddPiece(PageView page, RectTransform art, ArtPiece data)
        {
            var sprite = ResolveSprite(data.sprite);
            if (sprite == null)
            {
                Debug.LogWarning($"TutorialScreen: drawing '{data.sprite}' of page '{page.Data.id}' not found");
                return;
            }
            var ui = _ctx.Ui;
            var holder = ui.Rect("Piece_" + page.Pieces.Count, art);
            UiFactory.Place(holder, 0.5f, 0.5f, data.size, data.position);
            holder.localRotation = Quaternion.Euler(0, 0, data.rotation);
            holder.gameObject.AddComponent<Decoration>();   // the drawings of an illustration lie on each other on purpose (tile + pipe)
            var img = ui.Image("Drawing", holder, sprite, ResolveColor(data));
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            UiFactory.Stretch(img.rectTransform);
            if (!string.IsNullOrEmpty(data.label))
            {
                var label = ui.Label("Caption", art, data.label, _ctx.Style.smallSize, _ctx.Style.text, TextAnchor.UpperCenter, bold: true);
                UiFactory.Place(label.rectTransform, 0.5f, 0.5f, new Vector2(Math.Max(data.size.x + 40f, 200f), 56f),
                    data.position + new Vector2(0, -data.size.y / 2f - 34f));
                UiFactory.AutoSize(label, _ctx.Style.smallSize * 0.6f);
            }
            page.Pieces.Add((data, holder));
        }

        /// <summary>"icon:", "mask:", "card:", "ui:" from the Core, any other name from the game (null = not found).</summary>
        public Sprite ResolveSprite(string name) => ResolveSprite(_ctx, _game, name);

        public static Sprite ResolveSprite(AppServices ctx, MinigameModule game, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            int colon = name.IndexOf(':');
            string kind = colon > 0 ? name.Substring(0, colon) : null, rest = colon > 0 ? name.Substring(colon + 1) : name;
            var s = ctx.Style;
            switch (kind)
            {
                case "icon":
                case "mask":
                    return ctx.Icons != null ? ctx.Icons.Get(rest) : null;
                case "card":
                    return ctx.Cards != null ? ctx.Cards.Get(rest) : null;
                case "ui":
                    switch (rest)
                    {
                        case "starFull": return s.starFull;
                        case "starEmpty": return s.starEmpty;
                        case "roundYellow": return s.roundYellow;
                        case "roundCream": return s.roundCream;
                        case "challengeCircle": return s.circleSprite;
                        case "tile": return s.tileLevel;
                        default: return null;
                    }
                default:
                    return game?.GuideSprite(name);
            }
        }

        /// <summary>ErNa-021: the Challenge circle of a guide: the color of its game, or of the game chosen in Home (the introduction).</summary>
        Color ChallengeCircleColor()
        {
            var info = _game?.Info ?? _ctx.Games.Find(_ctx.Data.home.selectedGame) ?? (_ctx.Games.Games.Count > 0 ? _ctx.Games.Games[0] : null);
            return ModeSelectScreen.ChallengeColor(info, _ctx.Style.primary);
        }

        Color ResolveColor(ArtPiece data)
        {
            // ErNa-021: the Challenge circle takes the color of the game (the game of the guide, or the card chosen in Home)
            if (data.sprite != null && data.sprite.StartsWith("ui:challengeCircle")) return ChallengeCircleColor();
            if (string.IsNullOrEmpty(data.colorName)) return data.color;
            var f = typeof(UiKitStyle).GetField(data.colorName, BindingFlags.Public | BindingFlags.Instance);
            return f != null && f.FieldType == typeof(Color) ? (Color)f.GetValue(_ctx.Style) : data.color;
        }

        void Turn(int by)
        {
            int to = PageIndex + by;
            if (to < 0 || to >= _pages.Count) return;
            GameAudio.Play(AudioEvents.UiSwipe);
            Show(to);
        }

        /// <summary>A page at once (also previews and tests).</summary>
        public void Show(int index)
        {
            if (_pages.Count == 0) return;
            PageIndex = Mathf.Clamp(index, 0, _pages.Count - 1);
            for (int i = 0; i < _pages.Count; i++) _pages[i].Root.gameObject.SetActive(i == PageIndex);
            for (int i = 0; i < _dotImages.Count; i++)
                _dotImages[i].color = i == PageIndex ? _ctx.Style.text : new Color(_ctx.Style.textMuted.r, _ctx.Style.textMuted.g, _ctx.Style.textMuted.b, 0.35f);
            _arrows.Refresh(PageIndex, _pages.Count);
            _start.gameObject.SetActive(PageIndex == _pages.Count - 1);
            RefreshTexts();
            _clock = 0f;
            Animate(0f);
        }

        void RefreshTexts()
        {
            if (_pages.Count == 0) return;
            var page = _pages[PageIndex];
            page.Title.text = _ctx.Loc.Get(page.Data.title);
            var rules = _ctx.Puzzle != null ? _ctx.Puzzle.stars : null;
            for (int i = 0; i < page.Lines.Count; i++) page.Lines[i].text = GuideNumbers.Format(_ctx.Loc, page.Data.lines[i], rules);
            foreach (var label in page.Root.GetComponentsInChildren<LocalizedText>(true)) label.Refresh();
        }

        public override void OnShow()
        {
            _closing = false;
            RefreshTexts();
        }

        /// <summary>Skip, Start or Back: the tutorial counts as seen and closes (the game data never change).</summary>
        public void Close()
        {
            if (_closing) return;
            _closing = true;
            _onSeen?.Invoke();
            _ctx.Save();
            _ctx.Screens.Back();
            if (_ctx.Screens.Top == this) _closing = false;   // the manager was busy (a fade): the next tap tries again
        }

        public override bool HandleBack()
        {
            if (_closing) return false;
            Close();
            return true;
        }

        void Update()
        {
            if (_pages.Count == 0) return;
            _clock += Time.unscaledDeltaTime;
            Animate(_clock);
        }

        /// <summary>The short looping movement of the drawings of the page on screen (0 = the still picture of the previews).</summary>
        public void Animate(float time)
        {
            if (_pages.Count == 0) return;
            foreach (var (data, rect) in _pages[PageIndex].Pieces)
            {
                PieceMotions.At(data, time, out var offset, out float angle, out float scale);
                rect.anchoredPosition = data.position + offset;
                rect.localRotation = Quaternion.Euler(0, 0, data.rotation + angle);
                rect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
