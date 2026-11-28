using System;

namespace ResolverMaster.Core.Ads
{
    /// <summary>
    /// ErNa-013: one network's rewarded ad (AdMob on the phone, a fake one in the tests). Every callback arrives on the main thread.
    /// </summary>
    public interface IRewardedAdProvider
    {
        /// <summary>An ad is loaded and can be shown now.</summary>
        bool IsReady { get; }
        bool IsLoading { get; }

        /// <summary>Loads the next ad; <paramref name="done"/> says whether it worked.</summary>
        void Load(Action<bool> done);

        /// <summary>
        /// Shows the loaded ad. <paramref name="earned"/>: the network says the user earned the reward (usually before the close).
        /// <paramref name="closed"/> releases the UI; <paramref name="failed"/> rejects the show. Earned may arrive after closed.
        /// </summary>
        void Show(Action earned, Action closed, Action failed);
    }

    /// <summary>ErNa-013: what the app does around an ad (Core <c>AdOverlay</c>): block the game's input, pause the sound, show a message.</summary>
    public interface IAdHost
    {
        /// <summary>The ad is about to cover the app: block the input, pause music and effects.</summary>
        void AdStarted();
        /// <summary>The ad is over (closed or failed): input and sound back.</summary>
        void AdEnded();
        /// <summary>"Ad not available. Try again shortly." in the current language.</summary>
        void ShowNotAvailable();
    }

    /// <summary>
    /// ErNa-013: the rules of the real rewarded ads, without any Unity or AdMob type (tested with a fake provider):
    /// - the first ad is loaded once the SDK can request ads (<see cref="Start"/>: consent given and SDK initialised), the next one
    ///   right after every ad (closed or failed); a failed load is retried after a while;
    /// - the reward is given ONLY when the network says it was earned, never for a mere close; closed early, failed or not ready =
    ///   no reward ("not ready" and "failed" also show the "not available" message and start a new load);
    /// - UI is released after close; native entitlement is retained per show, even if delivered after UI completion.
    ///   A watchdog only recovers a missing close after an observed absence and return, counting active frames.
    /// The buttons stay enabled while no ad is on screen: a tap without a ready ad shows the message (the player always gets an answer).
    /// </summary>
    public sealed class RewardedAdController : IRewardedAdService
    {
        readonly IRewardedAdProvider _provider;
        readonly IAdHost _host;
        readonly float _watchdogSeconds, _retrySeconds;

        bool _started, _showing, _ended, _failed, _sawAway, _wasFocused;
        // Captured by this native show's callbacks; a new show never overwrites its entitlement.
        sealed class Receipt
        {
            public bool Earned, Failed, Finished, Paid;
            public long Id;
            public Action Reward;
        }
        Receipt _receipt;
        public Action<string> Diagnostic;
        void Trace(string message) => Diagnostic?.Invoke($"session={_showAttempt} {message}");
        long _showAttempt;
        int _endTicks;
        float _focusTime, _retryIn = -1f;
        Action _onFailedOrClosed;

        public RewardedAdController(IRewardedAdProvider provider, IAdHost host, float watchdogSeconds = 8f, float retrySeconds = 30f)
        {
            _provider = provider;
            _host = host;
            _watchdogSeconds = Math.Max(1f, watchdogSeconds);
            _retrySeconds = Math.Max(1f, retrySeconds);
        }

        /// <summary>The SDK can request ads (consent and initialisation done): ads are loaded from now on.</summary>
        public bool Started => _started;

        public bool IsAvailable => !_showing;

        public bool IsShowing => _showing;

        /// <summary>Called once the SDK is initialised and the consent allows ads: preloads the first ad.</summary>
        /// <summary>Blocks new shows and retries after consent withdrawal; an already running ad keeps its completion.</summary>
        public void Stop()
        {
            _started = false;
            _retryIn = -1f;
        }

        public void Start()
        {
            _started = true;
            LoadIfNeeded();
        }

        public void Show(Action onRewarded, Action onFailedOrClosed)
        {
            if (_showing)
            {
                onFailedOrClosed?.Invoke();
                return;
            }
            if (!_started || !_provider.IsReady)
            {
                _host?.ShowNotAvailable();
                LoadIfNeeded();
                onFailedOrClosed?.Invoke();
                return;
            }
            _showing = true;
            _ended = _failed = _sawAway = false;
            _wasFocused = true;
            _endTicks = 0;
            _focusTime = 0f;
            var receipt = _receipt = new Receipt { Reward = onRewarded };
            _onFailedOrClosed = onFailedOrClosed;
            _host?.AdStarted();
            // A callback is valid only for the show that registered it. The SDK may deliver
            // a previous ad's callbacks after the next ad has already started.
            long attempt = ++_showAttempt;
            receipt.Id = attempt;
            Trace("show");
            _provider.Show(
                () =>
                {
                    Diagnostic?.Invoke($"session={attempt} earned late={receipt.Finished}");
                    receipt.Earned = true;
                    if (receipt.Finished) Pay(receipt);
                },
                () => { if (attempt == _showAttempt) OnClosed(); },
                () =>
                {
                    receipt.Failed = true;
                    receipt.Reward = null;
                    if (attempt == _showAttempt) OnFailed();
                });
        }

        void Pay(Receipt receipt)
        {
            if (!receipt.Earned || receipt.Failed || receipt.Paid) return;
            receipt.Paid = true; // before user code: duplicate/reentrant callbacks cannot pay twice
            var reward = receipt.Reward;
            receipt.Reward = null;
            Diagnostic?.Invoke($"session={receipt.Id} reward-dispatched");
            reward?.Invoke();
        }

        void OnClosed()
        {
            if (_showing) { _ended = true; Trace("closed"); }
        }

        void OnFailed()
        {
            if (!_showing) return;
            _ended = true;
            _failed = true;
            _receipt.Failed = true;
            _receipt.Reward = null;
            Trace("failed");
        }

        /// <summary>Called by lifecycle callbacks even when Unity does not render a background frame.</summary>
        public void ObserveAppPresence(bool present)
        {
            if (!_showing || present) return;
            _sawAway = true;
            _wasFocused = false;
            _focusTime = 0f;
        }

        /// <summary>Every frame (unscaled time). <paramref name="hasFocus"/>: the app is in front (the ad is a separate screen).</summary>
        public void Tick(float dt, bool hasFocus)
        {
            if (_retryIn >= 0f)
            {
                _retryIn -= dt;
                if (_retryIn < 0f) LoadIfNeeded();
            }
            if (!_showing) return;
            if (_ended)
            {
                if (++_endTicks > 1) Finish();   // release UI; a late entitlement remains attached to its receipt
                return;
            }
            if (!hasFocus) { ObserveAppPresence(false); return; }
            if (!_sawAway) return; // Android can retain focus throughout a native ad.
            if (!_wasFocused) { _wasFocused = true; _focusTime = 0f; return; }
            _focusTime += Math.Max(0f, Math.Min(dt, 0.25f));
            if (_focusTime >= _watchdogSeconds) { Trace("watchdog-return"); Finish(); }   // recover a missing close after an observed return
        }

        void Finish()
        {
            var receipt = _receipt;
            receipt.Finished = true;
            var onFailedOrClosed = _onFailedOrClosed;
            _onFailedOrClosed = null;
            _showing = false;
            _host?.AdEnded();
            if (_failed) _host?.ShowNotAvailable();
            LoadIfNeeded();   // the next ad, right away
            Trace($"finish earned={receipt.Earned} failed={receipt.Failed}");
            if (receipt.Earned && !receipt.Failed) Pay(receipt);
            else onFailedOrClosed?.Invoke();
        }

        void LoadIfNeeded()
        {
            if (!_started || _showing || _provider.IsReady || _provider.IsLoading) return;
            _retryIn = -1f;
            _provider.Load(ok =>
            {
                if (!ok) _retryIn = _retrySeconds;
            });
        }
    }
}
