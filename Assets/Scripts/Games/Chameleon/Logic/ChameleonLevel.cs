using System;
using System.Collections.Generic;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// A saved Cami level (Story levels are generated once in the Editor and shipped as data). <see cref="cells"/> is the
    /// <see cref="ChameleonLayout"/> text form; <see cref="solution"/> one shortest way, a color digit per move (the light bulb uses it).
    /// </summary>
    [Serializable]
    public sealed class ChameleonLevel
    {
        /// <summary>1-based position in the Story (numbered across chapters: 1..63).</summary>
        public int number;
        /// <summary>1-based chapter.</summary>
        public int chapter;
        /// <summary>0-based position inside the chapter. (game, chapter, index) is the stable id used by the save.</summary>
        public int index;
        public string tier;
        public int seed;
        public int width;
        public int height;
        /// <summary>Minimum moves, exact (<see cref="ChameleonSolver"/>; checked again by the validator).</summary>
        public int minMoves;
        public string cells;
        public string solution;

        public ChameleonLayout CreateLayout() => ChameleonLayout.Parse(cells);

        public static string Encode(IEnumerable<int> colors) => string.Concat(colors);
    }

    /// <summary>The JSON file of the Story levels: Assets/Resources/Games/Chameleon/chameleon_story.json.</summary>
    [Serializable]
    public sealed class ChameleonLevelSet
    {
        public List<ChameleonLevel> levels = new List<ChameleonLevel>();
    }
}
