using ResolverMaster.Core.Guide;
using ResolverMaster.Games.Chameleon.View;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>"How to play" of Cami (2 pages, data for the Core tutorial screen).</summary>
    public static class ChameleonGuide
    {
        public static GuideBook Build()
        {
            ArtPiece P(string sprite, float x, float y, float w, float h) => new ArtPiece(sprite, x, y, w, h);
            const float s = 140f, d = 142f;
            var book = new GuideBook(ChameleonModule.Id);
            // page 1: Cami on his square, a finger-sized pulse on the square next to him
            book.Page("play", ChameleonKeys.Name, new[]
            {
                P(ChameleonArt.Tile(0), -d, d / 2, s, s), P(ChameleonArt.Tile(1), 0, d / 2, s, s).Move(PieceMotion.Pulse, 0.18f, 1.4f),
                P(ChameleonArt.Tile(2), d, d / 2, s, s), P(ChameleonArt.Tile(1), -d, -d / 2, s, s),
                P(ChameleonArt.Tile(1), 0, -d / 2, s, s), P(ChameleonArt.Tile(3), d, -d / 2, s, s),
                P(ChameleonArt.CamiBody("Normal"), -d, d / 2, 160, 160).Named("primary"),
                P(ChameleonArt.CamiDetails("Normal"), -d, d / 2, 160, 160),
            }, new GuideLine("chameleon.guide.play"));
            // page 2: the whole hiding place of one color, the bird above, the stones
            book.Page("hide", "chameleon.guide.hide.title", new[]
            {
                P(ChameleonArt.Tile(0), -d, -d / 2, s, s), P(ChameleonArt.Tile(0), 0, -d / 2, s, s), P(ChameleonArt.StoneName, d, -d / 2, s, s),
                P(ChameleonArt.CamiDetails("Happy"), -d, -d / 2, 160, 160),
                P(ChameleonArt.Bird("Look"), 40, 90, 240, 180).Move(PieceMotion.Bob, 14f, 2.2f),
            }, new GuideLine("chameleon.guide.hide"));
            return book;
        }
    }
}
