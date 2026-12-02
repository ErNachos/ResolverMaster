using System;
using System.Collections.Generic;
using UnityEngine;

namespace ResolverMaster.Core.Guide
{
    /// <summary>
    /// ErNa-019 (from the Crazy Surf "How to play" data, A-014): a text as data: its key and the names of the numbers of its {0}, {1}...
    /// (resolved by <see cref="GuideNumbers"/> from the rules in the code, so a text never says a number the game does not use).
    /// </summary>
    [Serializable]
    public sealed class GuideLine
    {
        public string key;
        public string[] args = new string[0];

        public GuideLine() { }

        public GuideLine(string key, params string[] args)
        {
            this.key = key;
            this.args = args ?? new string[0];
        }
    }

    public enum PieceMotion
    {
        None = 0,
        /// <summary>Up and down by <see cref="ArtPiece.amount"/>.</summary>
        Bob = 1,
        /// <summary>Grows by <see cref="ArtPiece.amount"/> (a fraction) and back.</summary>
        Pulse = 2,
        /// <summary>A quarter turn clockwise every period, quick, then still (a pipe tapped again and again).</summary>
        Turn = 3,
        /// <summary>Slides by <see cref="ArtPiece.offset"/> and comes back (a car, a sliding penguin).</summary>
        Slide = 4,
        /// <summary>Swings by amount degrees to both sides.</summary>
        Sweep = 5,
    }

    /// <summary>One drawing of an illustration: which one (a name the Core or the game resolves), where, how it moves, its caption.</summary>
    [Serializable]
    public sealed class ArtPiece
    {
        /// <summary>"icon:name" (IconLibrary), "mask:name" (tinted Material icon), "card:name" (Home card), "ui:starFull|starEmpty|tile",
        /// any other name is asked to the game (<see cref="Games.MinigameModule.GuideSprite"/>).</summary>
        public string sprite;
        /// <summary>From the centre of the illustration, and the box it fits in (canvas units).</summary>
        public Vector2 position;
        public Vector2 size = new Vector2(160f, 160f);
        public float rotation;
        public Color color = Color.white;
        /// <summary>Optional: the name of a color of the UI style (<c>UiKitStyle</c> field, e.g. "icon"): it wins over <see cref="color"/>.</summary>
        public string colorName;
        /// <summary>Optional caption under the drawing (a text key).</summary>
        public string label;
        public PieceMotion motion;
        public float amount;
        public Vector2 offset;
        /// <summary>Seconds of one cycle of the motion.</summary>
        public float period = 2f;
        /// <summary>Start of the cycle (0..1), so pieces of a row do not move together.</summary>
        public float phase;

        public ArtPiece() { }

        public ArtPiece(string sprite, float x, float y, float w, float h, string label = null)
        {
            this.sprite = sprite;
            position = new Vector2(x, y);
            size = new Vector2(w, h);
            this.label = label;
        }

        public ArtPiece Move(PieceMotion motion, float amount = 0f, float period = 2f, float phase = 0f)
        {
            this.motion = motion;
            this.amount = amount;
            this.period = period;
            this.phase = phase;
            return this;
        }

        public ArtPiece SlideBy(float dx, float dy, float period = 2.4f)
        {
            motion = PieceMotion.Slide;
            offset = new Vector2(dx, dy);
            this.period = period;
            return this;
        }

        public ArtPiece Turned(float degrees)
        {
            rotation = degrees;
            return this;
        }

        public ArtPiece Tint(Color c)
        {
            color = c;
            return this;
        }

        public ArtPiece Named(string styleColor)
        {
            colorName = styleColor;
            return this;
        }
    }

    /// <summary>One page of a guide: an illustration, a title and its text.</summary>
    [Serializable]
    public sealed class InfoPage
    {
        public string id;
        public string title;
        public GuideLine[] lines = new GuideLine[0];
        public ArtPiece[] art = new ArtPiece[0];
    }

    /// <summary>A guide: the pages shown one after the other (the 3 modes, or the rules of one game).</summary>
    public sealed class GuideBook
    {
        public string Id;
        public readonly List<InfoPage> Pages = new List<InfoPage>();

        public GuideBook(string id) => Id = id;

        public GuideBook Page(string id, string title, ArtPiece[] art, params GuideLine[] lines)
        {
            Pages.Add(new InfoPage { id = id, title = title, art = art ?? new ArtPiece[0], lines = lines ?? new GuideLine[0] });
            return this;
        }

        /// <summary>Every text key of the guide (titles, lines, captions): the validator and the tests check them in every language.</summary>
        public IEnumerable<string> Keys()
        {
            foreach (var p in Pages)
            {
                if (!string.IsNullOrEmpty(p.title)) yield return p.title;
                foreach (var l in p.lines)
                    if (!string.IsNullOrEmpty(l.key)) yield return l.key;
                foreach (var a in p.art)
                    if (!string.IsNullOrEmpty(a.label)) yield return a.label;
            }
        }
    }

    /// <summary>The motions of the pieces, pure math (0 at time 0: what the previews draw).</summary>
    public static class PieceMotions
    {
        public static void At(ArtPiece p, float time, out Vector2 offset, out float angle, out float scale)
        {
            offset = Vector2.zero;
            angle = 0f;
            scale = 1f;
            if (p.motion == PieceMotion.None || p.period <= 0f) return;
            float k = Mathf.Repeat(time / p.period + p.phase, 1f), wave = Mathf.Sin(k * 2f * Mathf.PI);
            switch (p.motion)
            {
                case PieceMotion.Bob:
                    offset.y = p.amount * wave;
                    break;
                case PieceMotion.Pulse:
                    scale = 1f + p.amount * 0.5f * (1f - Mathf.Cos(k * 2f * Mathf.PI));
                    break;
                case PieceMotion.Turn:
                    // still for most of the cycle, then a quick quarter turn; the turns add up (clockwise = negative z)
                    float turns = Mathf.Floor(time / p.period + p.phase), part = Mathf.Clamp01((k - 0.7f) / 0.3f);
                    angle = -90f * (turns + Mathf.SmoothStep(0f, 1f, part));
                    break;
                case PieceMotion.Slide:
                    // out (eased), a pause, back
                    float t = k < 0.45f ? Mathf.SmoothStep(0f, 1f, k / 0.45f) : k < 0.6f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f);
                    offset = p.offset * t;
                    break;
                case PieceMotion.Sweep:
                    angle = p.amount * wave;
                    break;
            }
        }
    }
}
