using ResolverMaster.Core.Guide;
using ResolverMaster.Games.Plumber.View;
using UnityEngine;

namespace ResolverMaster.Games.Plumber
{
    /// <summary>
    /// ErNa-019: "How to play" of the Plumber (2 pages, data for the Core tutorial screen). Drawings of the game itself: the pipe
    /// sprites drawn by code (<see cref="PipeSprites"/>), the Gemini source and fountain (<see cref="PlumberArt"/>). Rules checked on the
    /// code: a tap = a quarter turn = a move; no leaks, every fountain fed by its own color; a failed opening restarts the Story level;
    /// crosses and bridges never turn, locked pieces neither, and tapping them is not a move.
    /// </summary>
    public static class PlumberGuide
    {
        public const string Tile = "tile", Source = "source", Sink = "sink", Lock = "lock", BridgeTop = "bridgeTop";
        public static string Pipe(PieceKind kind) => "pipe:" + kind;

        public static GuideBook Build(PlumberConfig cfg)
        {
            Color pipe = cfg.pipeEmpty;
            ArtPiece P(string sprite, float x, float y, float size, string label = null) => new ArtPiece(sprite, x, y, size, size, label);
            ArtPiece Pipe(PieceKind k, float x, float y, float size) => P(PlumberGuide.Pipe(k), x, y, size).Tint(pipe);

            var book = new GuideBook(PlumberModule.Id);
            // page 1: source -> a pipe turned tap after tap -> fountain
            book.Page("play", "game.plumber.name", new[]
            {
                P(Tile, -190f, 20f, 180f), P(Source, -190f, 20f, 150f),
                P(Tile, 0f, 20f, 180f), Pipe(PieceKind.Curve, 0f, 20f, 180f).Move(PieceMotion.Turn, 0f, 1.2f),
                P(Tile, 190f, 20f, 180f), P(Sink, 190f, 20f, 150f),
            }, new GuideLine("plumber.guide.play"), new GuideLine("plumber.guide.water"));

            // page 2: the pieces
            const float s = 130f, top = 120f, bottom = -110f, dx = 220f;
            book.Page("pieces", "plumber.guide.pieces.title", new[]
            {
                P(Tile, -dx, top, s, "plumber.guide.straight"), Pipe(PieceKind.Straight, -dx, top, s),
                P(Tile, 0f, top, s, "plumber.guide.curve"), Pipe(PieceKind.Curve, 0f, top, s).Move(PieceMotion.Turn, 0f, 1.6f),
                P(Tile, dx, top, s, "plumber.guide.tee"), Pipe(PieceKind.Tee, dx, top, s),
                P(Tile, -dx, bottom, s, "plumber.guide.cross"), Pipe(PieceKind.Cross, -dx, bottom, s),
                P(Tile, 0f, bottom, s, "plumber.guide.bridge"), Pipe(PieceKind.Bridge, 0f, bottom, s), P(BridgeTop, 0f, bottom, s).Tint(pipe),
                P(Tile, dx, bottom, s, "plumber.guide.locked"), P(Lock, dx, bottom, s), Pipe(PieceKind.Straight, dx, bottom, s).Turned(-90f),
            }, new GuideLine("plumber.guide.pieces"), new GuideLine("plumber.guide.fixed"));
            return book;
        }

        /// <summary>The drawings named in <see cref="Build"/> (null = unknown name).</summary>
        public static Sprite Sprite(string name, PipeSprites pipes, PlumberArt art)
        {
            switch (name)
            {
                case Tile: return pipes.Tile;
                case Lock: return pipes.LockPlate;
                case BridgeTop: return pipes.BridgeTop;
                case Source: return art.Source(0);
                case Sink: return art.Sink(0);
            }
            if (name != null && name.StartsWith("pipe:") && System.Enum.TryParse(name.Substring(5), out PieceKind kind)) return pipes.Get(kind);
            return null;
        }
    }
}
