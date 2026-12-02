using System;
using System.Collections.Generic;
using ResolverMaster.Core.Save;

namespace ResolverMaster.Core.Guide
{
    /// <summary>
    /// ErNa-019: what the player has already seen of the tutorials (save block <c>tutorial</c>). Missing in older files: nothing seen, so
    /// a player who updates the app sees the introduction once too (with "Skip" well in view); the games' data never change.
    /// </summary>
    [Serializable]
    public sealed class TutorialBlock
    {
        /// <summary>The introduction to the three modes was shown (skipped or read to the end).</summary>
        public bool modesSeen;
        /// <summary>Ids (<c>GameInfo.Id</c>) of the games whose rules were shown.</summary>
        public List<string> gamesSeen = new List<string>();

        public void Sanitize()
        {
            gamesSeen ??= new List<string>();
            gamesSeen.RemoveAll(string.IsNullOrEmpty);
        }
    }

    /// <summary>ErNa-019: when a tutorial opens by itself (pure logic, tested in EditMode).</summary>
    public static class TutorialRules
    {
        static TutorialBlock Block(SaveData data)
        {
            data.tutorial ??= new TutorialBlock();
            data.tutorial.Sanitize();
            return data.tutorial;
        }

        /// <summary>The introduction to the modes opens by itself at start-up only until it has been seen once.</summary>
        public static bool ShouldShowIntro(SaveData data) => data != null && !Block(data).modesSeen;

        public static void MarkIntroSeen(SaveData data)
        {
            if (data != null) Block(data).modesSeen = true;
        }

        /// <summary>The rules of a game open by themselves the first time the player enters that game.</summary>
        public static bool ShouldShowGame(SaveData data, string gameId) =>
            data != null && !string.IsNullOrEmpty(gameId) && !Block(data).gamesSeen.Contains(gameId);

        public static void MarkGameSeen(SaveData data, string gameId)
        {
            if (data == null || string.IsNullOrEmpty(gameId)) return;
            var seen = Block(data).gamesSeen;
            if (!seen.Contains(gameId)) seen.Add(gameId);
        }
    }
}
