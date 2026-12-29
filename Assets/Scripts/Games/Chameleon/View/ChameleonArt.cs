using System;
using System.Collections.Generic;
using ResolverMaster.Core.UI;
using UnityEngine;

namespace ResolverMaster.Games.Chameleon.View
{
    /// <summary>
    /// The drawings of Cami. Cami and the bird come from the sprite library (Assets/Art/Chameleon: placeholders, or the Gemini drawings
    /// cut by Tools/Art/make_chameleon_art.py, same names and canvas sizes). Cami is two layers on one canvas: the body (grey shading,
    /// tinted by code with the zone color) and the details (outline, eyes...). Squares, patterns and stones are drawn by code.
    /// </summary>
    public sealed class ChameleonArt
    {
        public const string ResourcesPath = "Games/Chameleon/ChameleonArt";
        public const string AssetDir = "Assets/Art/Chameleon";
        public const string StoneName = "stone";
        /// <summary>Assets/Art/Chameleon/Stone.png.</summary>
        public const string DrawnStone = "Stone";

        public static readonly string[] CamiPoses = { "Normal", "Worried", "Happy", "Scared" };
        public static readonly string[] BirdPoses = { "Fly", "Look", "Leave" };
        /// <summary>Largest canvas of the drawings (the placeholders use it; make_chameleon_art.py fits the real ones into it).</summary>
        public const int CamiCanvas = 384, BirdCanvasWidth = 512, BirdCanvasHeight = 384;

        public static string CamiBody(string pose) => "Cami_" + pose + "_Body";
        public static string CamiDetails(string pose) => "Cami_" + pose + "_Details";
        public static string Bird(string pose) => "Bird_" + pose;
        public static string Tile(int color) => "tile" + color;

        /// <summary>Every file of the sprite library.</summary>
        public static IEnumerable<string> AllNames()
        {
            foreach (var p in CamiPoses)
            {
                yield return CamiBody(p);
                yield return CamiDetails(p);
            }
            foreach (var p in BirdPoses) yield return Bird(p);
        }

        static readonly Dictionary<string, Sprite> s_drawn = new Dictionary<string, Sprite>();
        readonly IconLibrary _library;
        readonly ChameleonConfig _cfg;

        ChameleonArt(IconLibrary library, ChameleonConfig cfg)
        {
            _library = library;
            _cfg = cfg;
        }

        public static ChameleonArt Load(ChameleonConfig cfg)
        {
            var lib = Resources.Load<IconLibrary>(ResourcesPath);
            if (lib == null) Debug.LogWarning("ChameleonArt: Resources/" + ResourcesPath + " missing: run Resolver Master > UI Kit > Rebuild Sprite Libraries.");
            return new ChameleonArt(lib, cfg);
        }

        public Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name == StoneName) return Stone();
            if (name.StartsWith("tile", StringComparison.Ordinal) && int.TryParse(name.Substring(4), out int c)) return Square(c);
            return _library != null ? _library.Get(name) : null;
        }

        /// <summary>A colored square with its pattern (dots, stripes, waves, checks, rings, triangles by palette index).</summary>
        public Sprite Square(int color)
        {
            var body = _cfg.ColorOf(color);
            var mark = Color.Lerp(body, Color.black, _cfg.patternShade);
            int ppc = Mathf.Max(32, _cfg.spritePixelsPerCell);
            string key = $"sq{color}_{ColorUtility.ToHtmlStringRGB(body)}_{ppc}_{_cfg.patternShade}";
            return Cached(key, () => SdfArt.Draw(key, ppc, 1f, 1f, p =>
            {
                float d = SdfArt.RoundBox(p, new Vector2(0.5f, 0.5f), new Vector2(0.485f, 0.485f), 0.14f);
                var c = SdfArt.Shape(d, 0.028f, body, ppc);
                if (d > -0.05f) return c;
                var m = SdfArt.Coverage(PatternDistance(color, p), ppc, mark);
                return SdfArt.Over(c, m);
            }));
        }

        /// <summary>Signed distance to the marks of a pattern (negative inside a mark), in cell units.</summary>
        static float PatternDistance(int pattern, Vector2 p)
        {
            const float step = 1f / 3f;
            float row = Mathf.Floor(p.y / step);
            var cell = new Vector2(Mathf.Repeat(p.x, step) - step / 2f, Mathf.Repeat(p.y, step) - step / 2f);
            switch (pattern)
            {
                case 0: return cell.magnitude - 0.062f;                                                    // dots
                case 1: return Mathf.Abs(Mathf.Repeat(p.x + p.y, 0.27f) - 0.135f) - 0.045f;                 // stripes
                case 2: return Mathf.Abs(Mathf.Repeat(p.y + 0.05f * Mathf.Sin(p.x * Mathf.PI * 6f), step) - step / 2f) - 0.032f;   // waves
                case 3:                                                                                     // checks
                    bool on = ((Mathf.FloorToInt(p.x * 5f) + Mathf.FloorToInt(p.y * 5f)) & 1) == 0;
                    float edge = Mathf.Min(Mathf.Abs(p.x * 5f - Mathf.Round(p.x * 5f)), Mathf.Abs(p.y * 5f - Mathf.Round(p.y * 5f))) / 5f;
                    return on ? -edge : edge;
                case 4: return Mathf.Abs(new Vector2(Mathf.Repeat(p.x, 0.5f) - 0.25f, Mathf.Repeat(p.y, 0.5f) - 0.25f).magnitude - 0.13f) - 0.026f;   // rings
                default:                                                                                    // small triangles
                    float x = Mathf.Repeat(p.x + (((int)row & 1) == 0 ? 0f : step / 2f), step) - step / 2f;
                    float h = cell.y + 0.065f;
                    return Mathf.Max(-h, Mathf.Abs(x) * 0.87f + h * 0.5f - 0.065f);
            }
        }

        /// <summary>CM-002: the drawn stone; the one made by code while the drawing is missing.</summary>
        public Sprite Stone()
        {
            var drawn = _library != null ? _library.Get(DrawnStone) : null;
            if (drawn != null) return drawn;
            var body = _cfg.stone;
            var dark = Color.Lerp(body, Color.black, 0.22f);
            var light = Color.Lerp(body, Color.white, 0.3f);
            int ppc = Mathf.Max(32, _cfg.spritePixelsPerCell);
            string key = $"stone_{ColorUtility.ToHtmlStringRGB(body)}_{ppc}";
            return Cached(key, () => SdfArt.Draw(key, ppc, 1f, 1f, p =>
            {
                float big = SdfArt.Ellipse(p, new Vector2(0.5f, 0.46f), new Vector2(0.47f, 0.42f));
                float top = SdfArt.Ellipse(p, new Vector2(0.4f, 0.64f), new Vector2(0.2f, 0.11f));
                var c = SdfArt.Shape(big, 0.04f, body, ppc);
                if (big > -0.05f) return c;
                c = SdfArt.Over(c, SdfArt.Coverage(top, ppc, light));
                return SdfArt.Over(c, SdfArt.Coverage(SdfArt.Seg(p, new Vector2(0.55f, 0.22f), new Vector2(0.72f, 0.4f)) - 0.02f, ppc, dark));
            }));
        }

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (!s_drawn.TryGetValue(key, out var sprite) || sprite == null) s_drawn[key] = sprite = make();
            return sprite;
        }
    }
}
