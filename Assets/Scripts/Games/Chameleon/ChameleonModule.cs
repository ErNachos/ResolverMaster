using System.Collections.Generic;
using System.Linq;
using ResolverMaster.Core.App;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.UI;
using ResolverMaster.Games.Chameleon.View;
using UnityEngine;
using UnityEngine.Scripting;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// Cami (CM-001): a chameleon hides from a hungry bird by painting the whole hiding place with its own color, one color per move.
    /// The game gives its rules, generator, solver, difficulty tables and art; everything else is Core.
    /// </summary>
    [Preserve]
    public sealed class ChameleonModule : MinigameModule
    {
        public const string Id = "chameleon";
        public const string StoryResourcesPath = "Games/Chameleon/chameleon_story";
        public const string Icon = "game_chameleon";

        static readonly GameInfo s_info = new GameInfo
        {
            Id = Id,
            NameKey = ChameleonKeys.Name,
            IconName = Icon,
            Availability = GameAvailability.Available,
            Order = 40,
            CardImage = "card_chameleon",
            BackgroundColor = UiKitStyle.Hex(0xE2F0D8),
            CardColor = UiKitStyle.Hex(0x97C96F),   // leaf green
        };

        List<ChameleonLevel> _story;
        StoryBook _book;
        IChallengeSource _challenge;
        ResolverMaster.Core.Guide.GuideBook _guide;
        ChameleonArt _guideArt;

        [Preserve] public ChameleonModule() { }

        public override GameInfo Info => s_info;

        public IReadOnlyList<ChameleonLevel> StoryLevels => _story ??= LoadStory();

        public override StoryBook Story => _book ??= BuildBook(StoryLevels, ChameleonConfig.LoadOrDefault().chapters);

        public override PuzzleBoard CreateBoard(AppServices ctx, RectTransform parent) => ChameleonBoardView.Create(ctx, parent, this);

        public override IChallengeSource Challenge => _challenge ??= ChameleonConfig.LoadOrDefault().CreateChallenge();

        public override ResolverMaster.Core.Guide.GuideBook Guide => _guide ??= ChameleonGuide.Build();

        public override Sprite GuideSprite(string name)
        {
            _guideArt ??= ChameleonArt.Load(ChameleonConfig.LoadOrDefault());
            return _guideArt.Get(name);
        }

        public static StoryBook BuildBook(IReadOnlyList<ChameleonLevel> levels, IReadOnlyList<ChapterTheme> themes) =>
            StoryBook.Build(Id, levels.Select(l => l.chapter).ToList(), themes, Icon);

        static List<ChameleonLevel> LoadStory()
        {
            var text = Resources.Load<TextAsset>(StoryResourcesPath);
            if (text == null)
            {
                Debug.LogWarning("ChameleonModule: Story levels missing (Resources/" + StoryResourcesPath + "). Run Resolver Master > Cami > Genera livelli Storia.");
                return new List<ChameleonLevel>();
            }
            return JsonUtility.FromJson<ChameleonLevelSet>(text.text)?.levels ?? new List<ChameleonLevel>();
        }
    }
}
