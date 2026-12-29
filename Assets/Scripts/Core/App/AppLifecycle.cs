using ResolverMaster.Core.UI;
using ResolverMaster.Core.UI.Screens;
using ResolverMaster.Core.Update;
using UnityEngine;

namespace ResolverMaster.Core.App
{
    /// <summary>
    /// CM-002: what happens at start and on every return from the background: the daily reminder is planned again and the store is asked
    /// for a newer version.
    /// </summary>
    public sealed class AppLifecycle : MonoBehaviour
    {
        AppServices _ctx;
        ForceUpdateGate _update;
        bool _paused;

        public static AppLifecycle Create(Transform parent, AppServices ctx, ForceUpdateGate update)
        {
            var go = new GameObject("AppLifecycle");
            go.transform.SetParent(parent, false);
            var lifecycle = go.AddComponent<AppLifecycle>();
            lifecycle._ctx = ctx;
            lifecycle._update = update;
            ctx.Reminder?.Refresh();
            update?.Check();
            return lifecycle;
        }

        /// <summary>The store's screen may open: no ad on screen and no level being played.</summary>
        public static bool CanPrompt(AppServices ctx) => !ctx.AdShowing && !(ctx.Screens != null && ctx.Screens.Top is GameScreen);

        void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _paused = true;
                return;
            }
            if (!_paused) return;
            _paused = false;
            _ctx?.Reminder?.Refresh();
            _update?.Check();
        }

        void Update() => _update?.Tick(Time.unscaledDeltaTime);
    }
}
