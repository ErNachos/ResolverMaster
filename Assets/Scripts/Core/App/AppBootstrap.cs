using ResolverMaster.Core.Audio;
using ResolverMaster.Core.Games;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Puzzle;
using ResolverMaster.Core.Save;
using ResolverMaster.Core.UI;
using ResolverMaster.Core.UI.Screens;
using ResolverMaster.Core.UI.Themes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ResolverMaster.Core.App
{
    /// <summary>
    /// The only component of the Main scene that starts things: loads save, language, minigame registry and style, then builds the UI.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        public const int TargetFrameRate = 60;

        public AppServices Context { get; private set; }

        void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;

            var style = Resources.Load<UiKitStyle>(UiKitStyle.ResourcesPath);
            var icons = Resources.Load<IconLibrary>(IconLibrary.ResourcesPath);
            if (style == null || icons == null)
            {
                Debug.LogError("AppBootstrap: UiKitStyle or IconLibrary missing in Resources/ResolverMaster. Run Resolver Master > Setup > Apply All.");
                return;
            }

            var store = SaveStore.Default();
            var data = store.Load();
            var language = LanguagePicker.Resolve(data.settings.language, Application.systemLanguage.ToString());

            Context = new AppServices
            {
                Loc = LocalizationLoader.Load(language),
                Data = data,
                Store = store,
                Games = GameRegistry.Discover(),
                Style = style,
                Icons = icons,
                Cards = Resources.Load<IconLibrary>(IconLibrary.CardsResourcesPath),
                Puzzle = PuzzleConfig.LoadOrDefault(),
                Themes = ThemeConfig.LoadOrDefault(),
            };

            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            AudioManager.Create(transform, data.settings, AudioConfig.LoadOrDefault());   // ErNa-010: music and effects
            var canvas = AppUi.CreateCanvas(style);
            canvas.transform.SetParent(transform, false);
            Context.AutoGuides = true;   // ErNa-019: the tutorials open by themselves (never in previews and tests)
            // CM-002: local notifications and Play in-app updates exist only on the phone
#if UNITY_ANDROID && !UNITY_EDITOR && RESOLVERMASTER_NOTIFICATIONS
            var notifications = Notifications.AndroidReminderNotifications.Create(transform, Context.Loc.Get(Notifications.DailyReminder.TitleKey));
            Context.Reminder = new Notifications.DailyReminder(notifications, data, () => Context.Loc, () => Context.Clock(), Context.Save);
#endif
            AppUi.Build(Context, (RectTransform)canvas.transform);
            Update.ForceUpdateGate update = null;
#if UNITY_ANDROID && !UNITY_EDITOR && RESOLVERMASTER_APPUPDATE
            update = new Update.ForceUpdateGate(Update.PlayAppUpdateService.Create(transform), () => AppLifecycle.CanPrompt(Context));
            Context.UpdateRequired.Bind(update);
#endif
            AppLifecycle.Create(transform, Context, update);
            // ErNa-019: the introduction to the modes, once, above the Home (also for players who update the app); "Skip" always in view
            if (Guide.TutorialRules.ShouldShowIntro(Context.Data)) TutorialScreen.OpenIntro(Context, immediate: true);
        }
    }
}
