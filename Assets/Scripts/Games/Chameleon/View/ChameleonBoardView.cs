using System;
using System.Collections.Generic;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Audio;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ResolverMaster.Games.Chameleon.View
{
    /// <summary>
    /// The Cami board on the Core game screen: a band of sky with the bird, under it the grid in the Core <see cref="BoardFrame"/>.
    /// A tap on a square next to Cami's zone paints the zone with its color (a quick wave from Cami); any other tap only shakes the
    /// square. The bird is just a sight: with a move limit (Challenge) it comes down as the moves run out. Solved: Cami fades into the
    /// ground and the bird leaves. Lost: the bird dives and carries Cami away. Every animation runs on real elapsed time.
    /// </summary>
    public sealed class ChameleonBoardView : PuzzleBoard
    {
        const float ShakeTime = 0.3f;

        ChameleonModule _module;
        ChameleonConfig _cfg;
        ChameleonArt _art;
        UiFactory _ui;
        BoardFrame _board;
        RectTransform _sky, _gridArea, _air;
        ChameleonTapArea _tap;
        ComponentPool<Image> _cells;
        readonly List<Image> _cellImages = new List<Image>();
        RectTransform _cami, _bird;
        CanvasGroup _camiGroup;
        Image _camiBody, _camiDetails, _birdImage;
        readonly ChameleonPuzzle _puzzle = new ChameleonPuzzle();
        Vector2 _fittedSize;

        float[] _delay = Array.Empty<float>();
        /// <summary>The color each square showed before the running wave.</summary>
        int[] _from = Array.Empty<int>();
        float _waveTime = -1f, _winTime = -1f, _lossTime = -1f, _shakeTime = -1f;
        int _shakeCell = -1;
        float _birdClock, _closeness;
        bool _winLeft;

        public ChameleonPuzzle Puzzle => _puzzle;
        public override IPuzzleSession Session => _puzzle;
        public override RectTransform GridRect => _board.Cells;
        public override int GridColumns => _puzzle.Layout?.Width ?? 0;
        public override int GridRows => _puzzle.Layout?.Height ?? 0;
        public override bool IsBusy => _waveTime >= 0f || _winTime >= 0f || _lossTime >= 0f;
        public override bool CanHint => !IsBusy && _puzzle.Layout != null && !_puzzle.IsSolved;
        public override bool HintUsed => _puzzle.HintUsed;
        public override bool LosesWhenOutOfMoves => true;
        public float CellSize => _board.Cell;

        public static ChameleonBoardView Create(AppServices ctx, RectTransform parent, ChameleonModule module)
        {
            var go = new GameObject("ChameleonBoard", typeof(RectTransform)) { layer = UiFactory.UiLayer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UiFactory.Stretch(rt);
            var view = go.AddComponent<ChameleonBoardView>();
            view.Build(ctx, module);
            return view;
        }

        void Build(AppServices ctx, ChameleonModule module)
        {
            _module = module;
            _ui = ctx.Ui;
            _cfg = ChameleonConfig.LoadOrDefault();
            _art = ChameleonArt.Load(_cfg);
            _puzzle.MaxStates = Mathf.Max(1000, _cfg.storyMaxStates);
            _sky = _ui.Rect("Sky", transform);
            _sky.anchorMin = new Vector2(0, 1);
            _sky.anchorMax = new Vector2(1, 1);
            _sky.pivot = new Vector2(0.5f, 1);
            _sky.sizeDelta = new Vector2(0, _cfg.skyHeight);
            _gridArea = _ui.Rect("GridArea", transform);
            UiFactory.Stretch(_gridArea, 0, 0, 0, _cfg.skyHeight);
            _board = BoardFrame.Create(_ui, _gridArea, _cfg.boardInset, _cfg.compactCellBelow, _cfg.compactFrameScale, _cfg.compactOverflow);
            _cells = new ComponentPool<Image>(() =>
            {
                var img = _ui.Image("Cell", _board.Cells, null, Color.white);
                img.raycastTarget = false;
                return img;
            });

            _cami = _ui.Rect("Cami", _board.Effects);
            _cami.gameObject.AddComponent<Decoration>();
            _camiGroup = _cami.gameObject.AddComponent<CanvasGroup>();
            _camiGroup.blocksRaycasts = false;
            _camiBody = Layer("Body", _cami);
            _camiDetails = Layer("Details", _cami);

            var tapGo = new GameObject("TapArea", typeof(RectTransform), typeof(CanvasRenderer)) { layer = UiFactory.UiLayer };
            tapGo.transform.SetParent(_board.Effects, false);
            UiFactory.Stretch((RectTransform)tapGo.transform);
            _tap = tapGo.AddComponent<ChameleonTapArea>();
            _tap.gameObject.AddComponent<Decoration>();
            _tap.Tapped += OnTapped;

            // the bird flies over everything of the board (it dives onto the grid when the run is lost)
            _air = _ui.Rect("Air", transform);
            UiFactory.Stretch(_air);
            _bird = _ui.Rect("Bird", _air);
            _bird.gameObject.AddComponent<Decoration>().mayLeaveScreen = true;
            _birdImage = Layer("Drawing", _bird);
        }

        Image Layer(string name, Transform parent)
        {
            var img = _ui.Image(name, parent, null, Color.white);
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.gameObject.AddComponent<Decoration>().mayLeaveScreen = true;
            UiFactory.Stretch(img.rectTransform);
            return img;
        }

        // ------------------------------------------------------------------ PuzzleBoard

        public override void SetMoveLimit(int limit)
        {
            _puzzle.MoveLimit = Mathf.Max(0, limit);
            _closeness = Closeness();
        }

        public override IReadOnlyList<int> MoveHistory => _puzzle.EncodedHistory();

        public override string CaptureState() => _puzzle.ZoneColor.ToString();

        public override bool RestoreMoves(IReadOnlyList<int> history)
        {
            if (history == null || history.Count == 0) return true;
            bool ok = _puzzle.ReplayEncoded(history);
            if (!ok) _puzzle.Restart();
            SnapVisuals();
            RaiseChanged();
            return ok;
        }

        public override void Load(LevelRequest request)
        {
            if (request.Mode == GameMode.Challenge)
            {
                LoadLevel(ChameleonChallenge.ToLevel(request.Index + 1, "", request.Seed, request.Data, request.MinMoves));
                return;
            }
            var levels = _module.StoryLevels;
            if (levels.Count == 0) throw new InvalidOperationException("no Cami Story levels");
            LoadLevel(levels[Mathf.Clamp(request.Index, 0, levels.Count - 1)]);
        }

        public void LoadLevel(ChameleonLevel level)
        {
            _puzzle.Load(level);
            BuildCells();
            SnapVisuals();
            Refit();
            RaiseChanged();
        }

        void BuildCells()
        {
            var l = _puzzle.Layout;
            _board.SetTheme(Theme);
            _cells.ReleaseAll();
            _cellImages.Clear();
            for (int c = 0; c < l.CellCount; c++)
            {
                var img = _cells.Get();
                int x = c % l.Width, y = c / l.Width;
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2((float)x / l.Width, 1f - (float)(y + 1) / l.Height);
                rt.anchorMax = new Vector2((float)(x + 1) / l.Width, 1f - (float)y / l.Height);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.name = $"Cell_{x}_{y}";
                _cellImages.Add(img);
            }
            _delay = new float[l.CellCount];
            _from = new int[l.CellCount];
        }

        public override void Refit()
        {
            if (_puzzle.Layout == null) return;
            if (!_board.Fit(_gridArea.rect.size, _puzzle.Layout.Width, _puzzle.Layout.Height)) return;
            _fittedSize = ((RectTransform)transform).rect.size;
            float cell = _board.Cell, size = cell * _cfg.camiSize;
            UiFactory.Place(_cami, 0, 1, new Vector2(size, size), new Vector2(cell / 2f - size / 2f, -cell / 2f + size / 2f));
            _cami.anchorMin = _cami.anchorMax = new Vector2(0, 1);
            _cami.pivot = new Vector2(0.5f, 0.5f);
            _cami.anchoredPosition = new Vector2(cell / 2f, -cell / 2f);
            float h = _cfg.birdHeight;
            _bird.anchorMin = _bird.anchorMax = _bird.pivot = new Vector2(0.5f, 0.5f);
            _bird.sizeDelta = new Vector2(h * ChameleonArt.BirdCanvasWidth / ChameleonArt.BirdCanvasHeight, h);
            Draw();
        }

        public override void SnapVisuals()
        {
            _waveTime = _winTime = _lossTime = _shakeTime = -1f;
            _shakeCell = -1;
            _birdClock = 0f;
            _winLeft = false;
            _closeness = Closeness();
            if (_puzzle.Layout != null) Draw();
        }

        public override void Undo()
        {
            if (IsBusy || !_puzzle.Undo(out _)) return;
            _closeness = Closeness();
            Draw();
            RaiseChanged();
        }

        public override void Restart()
        {
            if (IsBusy) return;
            _puzzle.Restart();
            SnapVisuals();
            RaiseChanged();
        }

        public override void ApplyHint()
        {
            if (!CanHint) return;
            int color = _puzzle.FindHint();
            var before = Shown();
            if (!_puzzle.ApplyHintColor(color)) return;
            Moved(before);
        }

        public override float PlayLoss()
        {
            _lossTime = 0f;
            GameAudio.Play(AudioEvents.ChameleonBirdCome, 1.15f);
            return _cfg.lossDive + _cfg.lossCarry;
        }

        // ------------------------------------------------------------------ input

        void OnTapped(Vector2 local)
        {
            var l = _puzzle.Layout;
            if (l == null) return;
            var rect = _tap.rectTransform.rect;
            int x = Mathf.FloorToInt((local.x - rect.xMin) / rect.width * l.Width);
            int y = Mathf.FloorToInt((rect.yMax - local.y) / rect.height * l.Height);
            if (x < 0 || y < 0 || x >= l.Width || y >= l.Height) return;
            TapCell(y * l.Width + x);
        }

        /// <summary>A tap on a square (also used by the tests).</summary>
        public void TapCell(int cell)
        {
            if (IsBusy || _puzzle.IsSolved) return;
            var before = Shown();
            if (!_puzzle.Tap(cell))
            {
                _shakeCell = cell;
                _shakeTime = 0f;
                GameAudio.Play(AudioEvents.ChameleonInvalid);
                return;
            }
            Moved(before);
        }

        int[] Shown()
        {
            var colors = new int[_puzzle.Layout.CellCount];
            for (int c = 0; c < colors.Length; c++) colors[c] = _puzzle.ColorAt(c);
            return colors;
        }

        /// <summary>Starts the wave of a move: every square of the zone, the farther from Cami the later.</summary>
        void Moved(int[] before)
        {
            var l = _puzzle.Layout;
            var distance = new int[l.CellCount];
            for (int i = 0; i < distance.Length; i++) distance[i] = -1;
            var queue = new Queue<int>();
            queue.Enqueue(0);
            distance[0] = 0;
            int far = 1, absorbed = 0;
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                far = Math.Max(far, distance[c]);
                for (int d = 0; d < 4; d++)
                {
                    int n = l.Neighbor(c, d);
                    if (n < 0 || distance[n] >= 0 || !_puzzle.InZone(n)) continue;
                    distance[n] = distance[c] + 1;
                    queue.Enqueue(n);
                }
            }
            for (int c = 0; c < l.CellCount; c++)
            {
                _from[c] = before[c];
                _delay[c] = distance[c] < 0 ? -1f : _cfg.waveTime * distance[c] / far;
                if (distance[c] >= 0 && before[c] != _puzzle.ZoneColor) absorbed++;
            }
            _waveTime = 0f;
            // a soft splash, a little higher when the zone takes many squares
            GameAudio.Play(AudioEvents.ChameleonSpread, 1f + Mathf.Min(0.35f, 0.02f * absorbed));
            float closeness = Closeness();
            if (!_puzzle.IsSolved && _puzzle.MoveLimit > 0 && _puzzle.MoveLimit - _puzzle.CountedMoves == 2 && closeness > _closeness)
                GameAudio.Play(AudioEvents.ChameleonBirdCome);
            _closeness = closeness;
            Draw();
            RaiseChanged();
        }

        /// <summary>0 = calm (Story, or a fresh level), 1 = no move left.</summary>
        float Closeness() => _puzzle.MoveLimit > 0 ? Mathf.Clamp01((float)_puzzle.CountedMoves / _puzzle.MoveLimit) : 0f;

        // ------------------------------------------------------------------ drawing

        void Update()
        {
            if (_puzzle.Layout == null) return;
            if (((RectTransform)transform).rect.size != _fittedSize) Refit();
            float dt = Time.unscaledDeltaTime;
            _birdClock += dt;
            if (_shakeTime >= 0f && (_shakeTime += dt) >= ShakeTime) _shakeTime = -1f;
            if (_waveTime >= 0f)
            {
                _waveTime += dt;
                if (_waveTime >= _cfg.waveTime + _cfg.popTime)
                {
                    _waveTime = -1f;
                    if (_puzzle.IsSolved)
                    {
                        _winTime = 0f;
                        _winLeft = false;
                        GameAudio.Play(AudioEvents.ChameleonHide);
                    }
                }
            }
            else if (_winTime >= 0f)
            {
                _winTime += dt;
                if (!_winLeft && _winTime >= _cfg.winHide + _cfg.winBird * 0.55f)
                {
                    _winLeft = true;
                    GameAudio.Play(AudioEvents.ChameleonBirdLeave);
                }
                if (_winTime >= _cfg.winHide + _cfg.winBird)
                {
                    _winTime = -1f;
                    Draw();
                    RaiseCompleted();
                }
            }
            else if (_lossTime >= 0f && _lossTime < _cfg.lossDive + _cfg.lossCarry) _lossTime += dt;   // stays at the end: Cami is gone
            Draw();
        }

        void Draw()
        {
            var l = _puzzle.Layout;
            if (l == null || _cellImages.Count != l.CellCount) return;
            for (int c = 0; c < l.CellCount; c++)
            {
                var img = _cellImages[c];
                int color = _puzzle.ColorAt(c);
                float scale = 1f;
                if (_waveTime >= 0f && _delay[c] >= 0f)
                {
                    float t = _waveTime - _delay[c];
                    if (t < 0f) color = _from[c];
                    else if (t < _cfg.popTime) scale = 1f + 0.12f * Mathf.Sin(Mathf.PI * t / _cfg.popTime);
                }
                img.sprite = l.IsStone(c) ? _art.Stone() : _art.Square(color);
                img.rectTransform.localScale = new Vector3(scale, scale, 1f);
                float dx = c == _shakeCell && _shakeTime >= 0f ? ShakeMotion.Offset(_shakeTime, ShakeTime, _board.Cell * 0.09f, 3) : 0f;
                img.rectTransform.anchoredPosition = new Vector2(dx, 0f);
            }
            DrawActors();
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        void DrawActors()
        {
            float cell = _board.Cell;
            if (cell <= 0f) return;
            var area = ((RectTransform)transform).rect;
            float width = area.width > 0 ? area.width : 1000f, height = area.height > 0 ? area.height : 1400f;
            float skyY = height / 2f - _cfg.skyHeight * 0.5f;
            var camiHome = new Vector2(cell / 2f, -cell / 2f);

            // the bird: slowly to and fro, looking down now and then; lower and bigger the closer the last move
            float sway = Mathf.Sin(_birdClock * 0.45f);
            float birdScale = 0.85f + 0.25f * _closeness, half = _bird.sizeDelta.y * birdScale / 2f;
            // from the top of the sky down to just over the grid: it never hides a square, the counter or a button
            float high = height / 2f - half, low = Mathf.Min(high, transform.InverseTransformPoint(_board.Cells.TransformPoint(new Vector3(0f, _board.Cells.rect.yMax))).y + half);
            float y = Mathf.Clamp(Mathf.Lerp(high, low, _closeness) + 8f * Mathf.Sin(_birdClock * 3f), low, high);
            var bird = new Vector2(sway * (width / 2f - _bird.sizeDelta.x / 2f - 20f), y);
            bool look = Mathf.Repeat(_birdClock, 6f) > 4.2f;
            string birdPose = look ? "Look" : "Fly", camiPose = _closeness >= 0.7f ? "Worried" : "Normal";
            float facing = Mathf.Cos(_birdClock * 0.45f) >= 0f ? 1f : -1f, alpha = 1f;
            var cami = camiHome;

            if (_puzzle.IsSolved && _waveTime < 0f)
            {
                // Cami hides; the bird comes over, does not see him and leaves
                float t = _winTime >= 0f ? _winTime : _cfg.winHide + _cfg.winBird;
                alpha = Mathf.Lerp(1f, _cfg.hiddenAlpha, Ease(t / _cfg.winHide));
                camiPose = "Happy";
                float u = (t - _cfg.winHide) / _cfg.winBird;
                var over = new Vector2(0f, skyY - 20f);
                if (u < 0.55f)
                {
                    bird = Vector2.Lerp(bird, over, Ease(u / 0.35f));
                    birdPose = u > 0.2f ? "Look" : "Fly";
                }
                else
                {
                    bird = Vector2.Lerp(over, new Vector2(width / 2f + _bird.sizeDelta.x, skyY + 10f), Ease((u - 0.55f) / 0.45f));
                    birdPose = "Leave";
                    facing = 1f;
                }
            }
            else if (_lossTime >= 0f)
            {
                // the dive, then both fly away (a chase, nothing violent)
                camiPose = "Scared";
                var target = (Vector2)transform.InverseTransformPoint(_board.Cells.TransformPoint(new Vector3(_board.Cells.rect.xMin + cell / 2f, _board.Cells.rect.yMax - cell / 2f)));
                // over Cami, the feet on him: Cami stays in sight under the bird
                var above = target + new Vector2(_cfg.birdHeight * 0.3f, _cfg.birdHeight * 0.62f);
                if (_lossTime < _cfg.lossDive)
                {
                    float u = Ease(_lossTime / _cfg.lossDive);
                    bird = Vector2.Lerp(bird, above, u);
                    birdPose = "Look";
                    birdScale = Mathf.Lerp(birdScale, 1.4f, u);
                }
                else
                {
                    float u = Ease((_lossTime - _cfg.lossDive) / _cfg.lossCarry);
                    var away = new Vector2(width / 2f + _bird.sizeDelta.x, skyY);   // out sideways: never over the counter
                    bird = Vector2.Lerp(above, away, u);
                    birdPose = "Fly";
                    birdScale = 1.4f;
                    cami = camiHome + (bird - above);
                    alpha = 1f - Ease((u - 0.8f) / 0.2f);
                }
                facing = 1f;
            }

            _camiBody.sprite = _art.Get(ChameleonArt.CamiBody(camiPose));
            _camiDetails.sprite = _art.Get(ChameleonArt.CamiDetails(camiPose));
            _camiBody.enabled = _camiBody.sprite != null;
            _camiDetails.enabled = _camiDetails.sprite != null;
            // the body takes the zone color, a little deeper so it stands out on the squares of that color
            var tint = Color.Lerp(_cfg.ColorOf(_puzzle.ZoneColor), Color.black, 0.08f);
            _camiBody.color = tint;
            _camiGroup.alpha = alpha;
            _cami.anchoredPosition = cami;
            _birdImage.sprite = _art.Get(ChameleonArt.Bird(birdPose));
            _birdImage.enabled = _birdImage.sprite != null;
            _bird.anchoredPosition = bird;
            _bird.localScale = new Vector3(birdScale * facing, birdScale, 1f);
        }

        // ------------------------------------------------------------------ previews

        public override void PreparePreview(BoardPreview state)
        {
            SnapVisuals();
            if (state == BoardPreview.Partial || state == BoardPreview.Solved)
            {
                _puzzle.Restart();
                var text = _puzzle.Level.solution ?? "";
                int moves = state == BoardPreview.Solved ? text.Length : text.Length / 2;
                var colors = new List<int>();
                for (int i = 0; i < moves; i++) colors.Add(text[i] - '0');
                _puzzle.ReplayEncoded(colors);
                SnapVisuals();
                RaiseChanged();
            }
        }

        /// <summary>Previews: the loss animation at <paramref name="seconds"/>.</summary>
        public void PreviewLoss(float seconds)
        {
            SnapVisuals();
            _lossTime = seconds;
            Draw();
        }

        /// <summary>Previews: the end of a win, at <paramref name="seconds"/> after Cami starts hiding.</summary>
        public void PreviewWin(float seconds)
        {
            _winTime = seconds;
            Draw();
            _winTime = -1f;
        }
    }
}
