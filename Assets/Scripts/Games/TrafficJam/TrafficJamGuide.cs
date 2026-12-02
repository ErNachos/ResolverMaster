using ResolverMaster.Core.Guide;
using ResolverMaster.Games.TrafficJam.View;
using UnityEngine;

namespace ResolverMaster.Games.TrafficJam
{
    /// <summary>
    /// ErNa-019: "How to play" of Traffic jam (2 pages, data for the Core tutorial screen), with the drawings of the game (Gemini cars
    /// and trucks, the exit gate drawn by code). Rules checked on the code: a vehicle moves only along its own line; one move = one
    /// slide, as far as the player wants; the red car (and in later chapters the blue one) leaves only through the exit of its color.
    /// </summary>
    public static class TrafficJamGuide
    {
        public const string Gate = "gate", GateArrows = "gateArrows";

        public static GuideBook Build(TrafficJamConfig cfg)
        {
            ArtPiece P(string sprite, float x, float y, float w, float h, string label = null) => new ArtPiece(sprite, x, y, w, h, label);
            var book = new GuideBook(TrafficJamModule.Id);
            // page 1: a yellow car moves aside, the red car drives up to its red exit
            book.Page("play", TrafficJamKeys.Name, new[]
            {
                P(Gate, 0f, 200f, 220f, 70f).Tint(cfg.TargetColor(0)), P(GateArrows, 0f, 200f, 220f, 70f),
                P("Car_Yellow", -60f, 40f, 90f, 175f).Turned(90f).SlideBy(-200f, 0f, 2.6f),
                P("Target_Red_Happy", 0f, -110f, 90f, 175f).SlideBy(0f, 150f, 2.6f),
                P("Truck_Teal", 230f, -60f, 90f, 290f),
            }, new GuideLine("trafficjam.guide.play"), new GuideLine("trafficjam.guide.goal"));
            // page 2: the blue car and the exits of their colors
            book.Page("targets", "trafficjam.guide.targets.title", new[]
            {
                P(Gate, -150f, 200f, 200f, 64f).Tint(cfg.TargetColor(0)), P(GateArrows, -150f, 200f, 200f, 64f),
                P("Target_Red_Happy", -150f, 0f, 100f, 194f, "trafficjam.guide.red").Move(PieceMotion.Bob, 12f, 2f),
                P(Gate, 150f, 200f, 200f, 64f).Tint(cfg.TargetColor(1)), P(GateArrows, 150f, 200f, 200f, 64f),
                P("Target_Blue_Happy", 150f, 0f, 100f, 194f, "trafficjam.guide.blue").Move(PieceMotion.Bob, 12f, 2f, 0.5f),
            }, new GuideLine("trafficjam.guide.targets"));
            return book;
        }

        public static Sprite Sprite(string name, TrafficSprites sprites, TrafficJamArt art)
        {
            switch (name)
            {
                case Gate: return sprites.GateBody;
                case GateArrows: return sprites.GateArrows;
                default: return art.Get(name);
            }
        }
    }
}
