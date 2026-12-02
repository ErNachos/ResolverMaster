using ResolverMaster.Core.Guide;
using ResolverMaster.Games.Penguin.View;
using UnityEngine;

namespace ResolverMaster.Games.Penguin
{
    /// <summary>
    /// ErNa-019: "How to play" of Pino (2 pages, data for the Core tutorial screen), with the Gemini drawings of the game. Rules checked
    /// on the code (docs/penguin-regole.md): one swipe = one move, Pino slides until something stops him; all the fish first, then the
    /// igloo; water = the level starts again; ice slides, rocks stop you before them, snow stops you on it, ice blocks are pushed;
    /// with two penguins both slide together and each goes into its own igloo.
    /// </summary>
    public static class PenguinGuide
    {
        public static GuideBook Build()
        {
            ArtPiece P(string sprite, float x, float y, float w, float h, string label = null) => new ArtPiece(sprite, x, y, w, h, label);
            var book = new GuideBook(PenguinModule.Id);
            const float tile = 150f;
            // page 1: Pino slides on the ice past a fish towards his igloo, water at the side
            book.Page("play", PenguinKeys.Name, new[]
            {
                P(PenguinLook.TileIce, -225f, -40f, tile, tile), P(PenguinLook.TileIce, -75f, -40f, tile, tile),
                P(PenguinLook.TileIce, 75f, -40f, tile, tile), P(PenguinLook.TileIce, 225f, -40f, tile, tile),
                P(PenguinLook.TileWater, -225f, 110f, tile, tile),
                P(PenguinLook.Fish, 75f, -40f, 100f, 100f).Move(PieceMotion.Bob, 8f, 1.6f),
                P(PenguinLook.IglooName(0, false), 225f, -20f, 150f, 170f),
                P(PenguinLook.FrontName(0, PenguinFace.Happy), -225f, -20f, 130f, 145f).SlideBy(300f, 0f, 2.8f),
            }, new GuideLine("penguin.guide.play"), new GuideLine("penguin.guide.goal"));
            // page 2: what is on the ice
            const float s = 120f, top = 120f, bottom = -110f, dx = 220f;
            book.Page("field", "penguin.guide.field.title", new[]
            {
                P(PenguinLook.TileIce, -dx, top, s, s, "penguin.guide.ice"),
                P(PenguinLook.TileIce, 0f, top, s, s, "penguin.guide.rock"), P(PenguinLook.Rock, 0f, top, s * 0.85f, s * 0.85f),
                P(PenguinLook.TileSnow, dx, top, s, s, "penguin.guide.snow"),
                P(PenguinLook.TileWater, -dx, bottom, s, s, "penguin.guide.water"),
                P(PenguinLook.TileIce, 0f, bottom, s, s, "penguin.guide.block"), P(PenguinLook.IceBlock, 0f, bottom, s * 0.85f, s * 0.85f).Move(PieceMotion.Sweep, 4f, 1.6f),
                P(PenguinLook.FrontName(1, PenguinFace.Normal), dx, bottom, s, s * 1.1f, "penguin.guide.second").Move(PieceMotion.Bob, 8f, 2f),
            }, new GuideLine("penguin.guide.field"), new GuideLine("penguin.guide.two"));
            return book;
        }
    }
}
