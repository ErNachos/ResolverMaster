using System;
using System.Diagnostics;
using System.IO;
using ResolverMaster.Core.UI;
using ResolverMaster.Games.Chameleon.View;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ResolverMaster.Editor.Chameleon
{
    /// <summary>
    /// CM-001: the Cami drawings while the Gemini ones are not there yet, made with the SdfArt shapes, with the names of
    /// Tools/Art/make_chameleon_art.py (which overwrites them). Only missing files are written: a real drawing is never replaced here.
    /// </summary>
    public static class ChameleonPlaceholderArt
    {
        const string CardPath = UiKitAssets.CardsDir + "/card_chameleon.png";
        const string IconPath = UiKitAssets.IconsDir + "/game_chameleon.png";
        const float Line = 0.018f;

        static readonly Color Clear = new Color(0, 0, 0, 0);
        static readonly Color Paint = new Color(0.95f, 0.95f, 0.95f, 1f);

        [MenuItem("Resolver Master/Cami/Importa disegni (ArtSource\\CM)")]
        public static void Import()
        {
            var start = new ProcessStartInfo("python", "Tools/Art/make_chameleon_art.py")
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd(), error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0) Debug.LogError("make_chameleon_art.py failed: " + error);
                else Debug.Log(output);
            }
            AssetDatabase.Refresh();
            Ensure();
            UiKitAssets.RebuildSpriteLibraries();
            ConfigAssets.EnsureAll();
        }

        /// <summary>Writes every missing drawing (batchmode safe).</summary>
        public static void Ensure()
        {
            int written = 0;
            foreach (var pose in ChameleonArt.CamiPoses)
            {
                written += Write(Art(ChameleonArt.CamiBody(pose)), ChameleonArt.CamiCanvas, ChameleonArt.CamiCanvas, p => CamiBody(p));
                written += Write(Art(ChameleonArt.CamiDetails(pose)), ChameleonArt.CamiCanvas, ChameleonArt.CamiCanvas, p => CamiDetails(p, pose));
            }
            foreach (var pose in ChameleonArt.BirdPoses)
                written += Write(Art(ChameleonArt.Bird(pose)), ChameleonArt.BirdCanvasWidth, ChameleonArt.BirdCanvasHeight, p => Bird(p, pose));
            written += Write(CardPath, 960, 800, Card);
            written += Write(IconPath, 128, 128, IconMask);
            if (written > 0) AssetDatabase.Refresh();
        }

        static string Art(string name) => ChameleonArt.AssetDir + "/" + name + ".png";

        /// <summary>Pixel function in units of the canvas height (y up).</summary>
        static int Write(string path, int width, int height, Func<Vector2, Color> pixel)
        {
            if (File.Exists(path)) return 0;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = pixel(new Vector2((x + 0.5f) / height, (y + 0.5f) / height));
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return 1;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>Plain fill with soft edges, for a canvas <paramref name="ppc"/> pixels tall.</summary>
        static Color Fill(float d, Color color, int ppc = 384) => SdfArt.Coverage(d, ppc, color);

        static Color Over(Color under, float d, Color color, int ppc = 384) => SdfArt.Over(under, Fill(d, color, ppc));

        static float Circle(Vector2 p, float x, float y, float r) => (p - V(x, y)).magnitude - r;

        // ------------------------------------------------------------------ Cami

        static float CamiShape(Vector2 p)
        {
            float body = SdfArt.Ellipse(p, V(0.47f, 0.36f), V(0.29f, 0.22f));
            float head = SdfArt.Ellipse(p, V(0.66f, 0.55f), V(0.23f, 0.21f));
            float crest = SdfArt.Ellipse(p, V(0.57f, 0.73f), V(0.11f, 0.08f));
            // the curled tail: a ring on the left, open towards the body
            float tail = Mathf.Abs((p - V(0.2f, 0.3f)).magnitude - 0.115f) - 0.042f;
            if (p.x > 0.2f && p.y > 0.3f) tail = Mathf.Max(tail, Circle(p, 0.3f, 0.36f, 0.12f));
            float feet = Mathf.Min(SdfArt.Ellipse(p, V(0.36f, 0.14f), V(0.085f, 0.06f)), SdfArt.Ellipse(p, V(0.63f, 0.14f), V(0.085f, 0.06f)));
            return Mathf.Min(Mathf.Min(body, head), Mathf.Min(crest, Mathf.Min(tail, feet)));
        }

        static Color CamiBody(Vector2 p) => Fill(CamiShape(p), Paint);

        static Color CamiDetails(Vector2 p, string pose)
        {
            float shape = CamiShape(p);
            var c = Fill(Mathf.Abs(shape + Line / 2f) - Line / 2f, Color.black);
            c = Over(c, Mathf.Max(shape + Line, SdfArt.Ellipse(p, V(0.5f, 0.27f), V(0.19f, 0.09f))), new Color(1f, 1f, 1f, 0.55f));
            bool scared = pose == "Scared", happy = pose == "Happy", worried = pose == "Worried";
            float eyeR = scared ? 0.115f : 0.095f;
            if (happy)
            {
                // closed, smiling eye
                c = Over(c, Mathf.Max(Mathf.Abs(Circle(p, 0.7f, 0.56f, 0.06f)) - 0.012f, 0.56f - p.y), Color.black);
                c = Over(c, Mathf.Max(Mathf.Abs(Circle(p, 0.72f, 0.5f, 0.09f)) - 0.011f, p.y - 0.46f), Color.black);
                return c;
            }
            c = Over(c, Circle(p, 0.69f, 0.59f, eyeR), Color.black);
            c = Over(c, Circle(p, 0.69f, 0.59f, eyeR - Line), Color.white);
            c = Over(c, Circle(p, 0.72f, worried ? 0.57f : 0.59f, scared ? 0.025f : 0.045f), Color.black);
            if (scared) c = Over(c, SdfArt.Ellipse(p, V(0.76f, 0.43f), V(0.04f, 0.05f)), Color.black);
            else if (worried)
            {
                c = Over(c, SdfArt.Seg(p, V(0.63f, 0.71f), V(0.75f, 0.69f)) - 0.012f, Color.black);
                c = Over(c, SdfArt.Seg(p, V(0.72f, 0.43f), V(0.82f, 0.44f)) - 0.011f, Color.black);
                c = Over(c, SdfArt.Ellipse(p, V(0.51f, 0.62f), V(0.025f, 0.04f)), new Color(0.6f, 0.85f, 1f, 1f));
            }
            else c = Over(c, Mathf.Max(Mathf.Abs(Circle(p, 0.76f, 0.51f, 0.075f)) - 0.011f, p.y - 0.47f), Color.black);
            return c;
        }

        // ------------------------------------------------------------------ bird

        static readonly Color Feathers = new Color(0.55f, 0.36f, 0.3f), Wing = new Color(0.42f, 0.27f, 0.23f), Beak = new Color(0.96f, 0.68f, 0.2f);

        static Color Outlined(Color under, float d, Color color)
        {
            var c = Over(under, d - 0.012f, Color.black);
            return Over(c, d + 0.008f, color);
        }

        /// <summary>The bird faces right, on a 4:3 canvas.</summary>
        static Color Bird(Vector2 p, string pose)
        {
            bool look = pose == "Look", leave = pose == "Leave";
            var head = look ? V(0.95f, 0.45f) : V(0.92f, 0.61f);
            var c = Clear;
            // tail
            c = Outlined(c, SdfArt.Seg(p, V(0.45f, 0.47f), V(0.19f, leave ? 0.4f : 0.56f)) - 0.075f, Wing);
            c = Outlined(c, SdfArt.Ellipse(p, V(0.62f, 0.47f), V(0.27f, 0.19f)), Feathers);
            c = Outlined(c, Circle(p, head.x, head.y, 0.17f), Feathers);
            float tip = look ? -0.12f : -0.01f;
            c = Outlined(c, SdfArt.Seg(p, head + V(0.15f, 0.01f), head + V(0.25f, tip)) - 0.035f, Beak);
            var eye = head + V(0.05f, 0.045f);
            if (leave) c = Over(c, SdfArt.Seg(p, eye + V(-0.05f, 0.015f), eye + V(0.04f, -0.01f)) - 0.014f, Color.black);
            else
            {
                c = Over(c, Circle(p, eye.x, eye.y, 0.058f), Color.black);
                c = Over(c, Circle(p, eye.x, eye.y, 0.043f), Color.white);
                c = Over(c, Circle(p, eye.x + 0.015f, eye.y - (look ? 0.02f : 0f), 0.022f), Color.black);
                c = Over(c, SdfArt.Seg(p, eye + V(-0.06f, 0.09f), eye + V(0.05f, 0.055f)) - 0.014f, Color.black);   // hungry brow
            }
            var wingTip = leave ? V(0.36f, 0.19f) : look ? V(0.35f, 0.72f) : V(0.42f, 0.9f);
            c = Outlined(c, SdfArt.Seg(p, V(0.64f, 0.52f), wingTip) - 0.08f, Wing);
            return c;
        }

        // ------------------------------------------------------------------ Home card and icon

        static Color Card(Vector2 p)
        {
            // 1.2 x 1: a big leaf, Cami on it, the bird looking down from the corner
            var c = Clear;
            float leaf = SdfArt.Ellipse(p, V(0.55f, 0.36f), V(0.53f, 0.3f));
            c = Over(c, leaf - 0.012f, Color.black, 800);
            c = Over(c, leaf, new Color(0.85f, 0.9f, 0.45f), 800);
            c = Over(c, SdfArt.Seg(p, V(0.08f, 0.33f), V(1.02f, 0.4f)) - 0.008f, new Color(0.6f, 0.68f, 0.28f), 800);
            var q = (p - V(0.12f, 0.1f)) / 0.82f;
            var body = CamiBody(q);
            body = new Color(body.r * 0.36f, body.g * 0.72f, body.b * 0.3f, body.a);
            c = SdfArt.Over(c, SdfArt.Over(body, CamiDetails(q, "Normal")));
            var bird = Bird((p - V(0.6f, 0.62f)) / 0.42f, "Look");
            return SdfArt.Over(c, bird);
        }

        static Color IconMask(Vector2 p)
        {
            float d = Mathf.Max(CamiShape(p), -Circle(p, 0.69f, 0.59f, 0.07f));
            d = Mathf.Min(d, Circle(p, 0.71f, 0.58f, 0.028f));
            return Fill(d, Color.white, 128);
        }
    }
}
