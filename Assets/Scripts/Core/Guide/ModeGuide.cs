using System;
using System.Collections.Generic;
using System.Globalization;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Puzzle;
using UnityEngine;

namespace ResolverMaster.Core.Guide
{
    /// <summary>
    /// ErNa-019: the numbers the tutorial texts speak about, taken from the rules in the code (never written in a text by hand):
    /// a text says "{0} undos" and the value comes from here, so the text follows the game if a rule changes.
    /// </summary>
    public static class GuideNumbers
    {
        public const string MaxStars = "maxStars", HintStars = "hintStars", Undos = "undos", DailyLevels = "dailyLevels", DailyMax = "dailyMax";

        public static readonly string[] All = { MaxStars, HintStars, Undos, DailyLevels, DailyMax };

        /// <summary>The value of a named number (<paramref name="rules"/>: the star rules of the app; null = defaults).</summary>
        public static bool TryGet(string name, StarRules rules, out int value)
        {
            rules ??= new StarRules();
            switch (name)
            {
                case MaxStars: value = StarRating.MaxStars; return true;
                case HintStars: value = Math.Max(1, rules.maxStarsWithHint); return true;
                case Undos: value = ChallengeRunState.UndosPerRun; return true;
                case DailyLevels: value = DailyChallenge.Levels; return true;
                case DailyMax: value = DailyChallenge.MaxStars; return true;
                default: value = 0; return false;
            }
        }

        /// <summary>The text of a line in the current language, its numbers filled in.</summary>
        public static string Format(Localizer loc, GuideLine line, StarRules rules)
        {
            string text = loc.Get(line.key);
            if (line.args == null || line.args.Length == 0) return text;
            var values = new object[line.args.Length];
            for (int i = 0; i < values.Length; i++)
                values[i] = TryGet(line.args[i], rules, out int v) ? v.ToString(CultureInfo.InvariantCulture) : "?";
            try { return string.Format(CultureInfo.InvariantCulture, text, values); }
            catch (FormatException) { return text; }
        }
    }

    /// <summary>
    /// ErNa-019, part 1: the introduction to the three modes (5 pages), the same for every game. Illustrations made of drawings already
    /// in the app: the Home cards of the games, stars, the light bulb, the trophy, the calendar and the streak flame.
    /// </summary>
    public static class ModeGuide
    {
        public const string Id = "modes";

        public static GuideBook Build(IReadOnlyList<GameInfo> games)
        {
            var book = new GuideBook(Id);

            // 1. welcome: the cards of the games, side by side, gently bobbing
            var cards = new List<ArtPiece>();
            int n = games != null ? Math.Min(3, games.Count) : 0;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * 260f;
                cards.Add(new ArtPiece("card:" + games[i].CardImage, x, i == 1 ? 20f : -10f, 240f, 320f).Turned((1 - i) * 6f)
                    .Move(PieceMotion.Bob, 12f, 2.4f, i / 3f));
            }
            book.Page("welcome", LocKeys.TutorialWelcomeTitle, cards.ToArray(), new GuideLine(LocKeys.TutorialWelcomeText));

            // 2. story: three stars and the light bulb
            book.Page("story", LocKeys.ModeStory, new[]
            {
                new ArtPiece("ui:starFull", -230f, 30f, 130f, 130f).Move(PieceMotion.Pulse, 0.12f, 1.8f, 0f),
                new ArtPiece("ui:starFull", -80f, 70f, 150f, 150f).Move(PieceMotion.Pulse, 0.12f, 1.8f, 0.15f),
                new ArtPiece("ui:starFull", 70f, 30f, 130f, 130f).Move(PieceMotion.Pulse, 0.12f, 1.8f, 0.3f),
                new ArtPiece("ui:roundYellow", 250f, 20f, 170f, 170f),
                new ArtPiece("icon:icon_help", 250f, 24f, 104f, 104f).Move(PieceMotion.Sweep, 10f, 2f),
            }, new GuideLine(LocKeys.TutorialStoryText, GuideNumbers.MaxStars), new GuideLine(LocKeys.TutorialStoryHint, GuideNumbers.HintStars));

            // 3. challenge: the trophy and a row of stars that adds up
            book.Page("challenge", LocKeys.ModeChallenge, new[]
            {
                new ArtPiece("ui:challengeCircle", 0f, 40f, 230f, 230f),
                new ArtPiece("icon:icon_trophy", 0f, 44f, 150f, 150f).Move(PieceMotion.Pulse, 0.08f, 1.8f),
                new ArtPiece("ui:starFull", -230f, -40f, 90f, 90f).Move(PieceMotion.Bob, 10f, 2f, 0f),
                new ArtPiece("ui:starFull", 230f, -40f, 90f, 90f).Move(PieceMotion.Bob, 10f, 2f, 0.5f),
            }, new GuideLine(LocKeys.TutorialChallengeText), new GuideLine(LocKeys.TutorialChallengeLives, GuideNumbers.Undos),
                new GuideLine(LocKeys.TutorialChallengeScore));

            // 4. daily challenge: the calendar and the streak flame
            book.Page("daily", LocKeys.TutorialDailyTitle, new[]
            {
                new ArtPiece("ui:roundCream", -90f, 30f, 190f, 190f),
                new ArtPiece("icon:icon_calendar", -90f, 34f, 120f, 120f),
                new ArtPiece("mask:streak", 120f, 30f, 120f, 120f).Named("offMark").Move(PieceMotion.Pulse, 0.12f, 1.4f),
            }, new GuideLine(LocKeys.TutorialDailyText, GuideNumbers.DailyLevels), new GuideLine(LocKeys.TutorialDailyScore, GuideNumbers.DailyMax));

            // 5. ready
            book.Page("ready", LocKeys.TutorialReadyTitle, new[]
            {
                new ArtPiece("ui:roundCream", 0f, 30f, 190f, 190f),
                new ArtPiece("mask:how_to_play", 0f, 30f, 120f, 120f).Named("icon").Move(PieceMotion.Bob, 10f, 2f),
            }, new GuideLine(LocKeys.TutorialReadyText));
            return book;
        }
    }
}
