#if RESOLVERMASTER_ADMOB
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace ResolverMaster.Core.Ads
{
    /// <summary>
    /// ErNa-013: AdMob on the phone (never in the Editor). At start-up: consent update (UMP) and form if required, then, only when
    /// the consent allows it (<c>CanRequestAds</c>), the SDK initialisation and the first rewarded ad (<see cref="RewardedAdController"/>).
    /// A consent that cannot be updated (no network, error) never blocks the game: ads stay unavailable until the consent is obtained
    /// (next start). Every SDK callback is moved to the main thread. Ids from <see cref="AdMobIds"/>, by build kind.
    /// </summary>
    public sealed class AdMobRuntime : MonoBehaviour, IConsentService
    {
        readonly ConcurrentQueue<Action> _mainThread = new ConcurrentQueue<Action>();
        RewardedAdController _controller;
        AdMobRewardedProvider _provider;
        bool _initialized;
        BuildKind _kind;
        AdConfig _config;
        bool _initStarted, _hasFocus = true, _paused;

        public event Action Changed;

        public RewardedAdController Controller => _controller;

        /// <summary>Creates the runtime (a child of <paramref name="parent"/>) and returns it; the ads start from its <c>Start</c>.</summary>
        public static AdMobRuntime Create(Transform parent, BuildKind kind, AdConfig config, IAdHost host)
        {
            var go = new GameObject("AdMob");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<AdMobRuntime>();
            rt._kind = kind;
            rt._config = config;
            var provider = new AdMobRewardedProvider(AdMobIds.RewardedUnitId(kind), rt.Post);
            rt._provider = provider;
            rt._controller = new RewardedAdController(provider, host, config.adWatchdogSeconds, config.loadRetrySeconds);
            rt._controller.Diagnostic = message => Debug.Log("Rewarded06 " + message);
            return rt;
        }

        /// <summary>Runs <paramref name="action"/> on the main thread (next Update).</summary>
        void Post(Action action)
        {
            if (action != null) _mainThread.Enqueue(action);
        }

        void Start()
        {
            // One dispatch boundary: SDK callbacks enqueue into Post; Unity objects are touched only in Update.
#pragma warning disable CS0618
            MobileAds.RaiseAdEventsOnUnityMainThread = false;
#pragma warning restore CS0618
            var request = new ConsentRequestParameters();
            if (_kind != BuildKind.Release && _config.consentDebugEea)
                request.ConsentDebugSettings = new ConsentDebugSettings
                {
                    DebugGeography = DebugGeography.EEA,
                    TestDeviceHashedIds = new List<string>(_config.consentTestDeviceIds ?? new string[0]),
                };
            ConsentInformation.Update(request, error => Post(() => OnConsentUpdated(error)));
            // consent of an earlier start still valid: no need to wait for the update
            if (ConsentInformation.CanRequestAds()) InitializeAds();
        }

        void OnConsentUpdated(FormError error)
        {
            if (error != null)
            {
                Debug.LogWarning($"Rewarded06 consent-update-error code={error.ErrorCode}");
                ApplyConsent(discardLoaded: true);
                return;
            }
            ConsentForm.LoadAndShowConsentFormIfRequired(formError => Post(() =>
            {
                if (formError != null) Debug.LogWarning($"Rewarded06 consent-form-error code={formError.ErrorCode}");
                ApplyConsent(discardLoaded: true);
            }));
        }

        void InitializeAds()
        {
            if (_initStarted) return;
            _initStarted = true;
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.T,
            });
            MobileAds.Initialize(_ => Post(() =>
            {
                _initialized = true;
                ApplyConsent();
            }));
        }

        void ApplyConsent(bool discardLoaded = false)
        {
            if (discardLoaded) _provider.Discard();
            if (!ConsentInformation.CanRequestAds()) _controller.Stop();
            else if (_initialized) _controller.Start();
            else InitializeAds();
            Debug.Log($"Rewarded06 consent canRequest={ConsentInformation.CanRequestAds()} initialized={_initialized}");
            Changed?.Invoke();
        }

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions(Action done)
        {
            ConsentForm.ShowPrivacyOptionsForm(error => Post(() =>
            {
                if (error != null) Debug.LogWarning($"Rewarded06 privacy-form-error code={error.ErrorCode}");
                ApplyConsent(discardLoaded: true);
                done?.Invoke();
            }));
        }

        void OnApplicationFocus(bool focus)
        {
            _hasFocus = focus;
            _controller?.ObserveAppPresence(focus && !_paused);
            Debug.Log($"Rewarded06 focus={focus}");
        }

        void OnApplicationPause(bool paused)
        {
            _paused = paused;
            _controller?.ObserveAppPresence(_hasFocus && !paused);
            Debug.Log($"Rewarded06 paused={paused}");
        }

        void Update()
        {
            while (_mainThread.TryDequeue(out var action))
            {
                try { action(); }
                catch (Exception e) { Debug.LogException(e); }
            }
            _controller.Tick(Time.unscaledDeltaTime, _hasFocus && !_paused);
        }
    }

    /// <summary>ErNa-013: the AdMob rewarded ad behind <see cref="IRewardedAdProvider"/> (one unit id, chosen by build kind).</summary>
    sealed class AdMobRewardedProvider : IRewardedAdProvider
    {
        readonly string _unitId;
        readonly Action<Action> _post;
        RewardedAd _ad;
        long _loadVersion;

        public AdMobRewardedProvider(string unitId, Action<Action> post)
        {
            _unitId = unitId;
            _post = post;
        }

        public bool IsReady => ConsentInformation.CanRequestAds() && _ad != null && _ad.CanShowAd();

        public bool IsLoading { get; private set; }

        public void Discard()
        {
            ++_loadVersion;
            IsLoading = false;
            _ad?.Destroy();
            _ad = null;
        }

        public void Load(Action<bool> done)
        {
            if (!ConsentInformation.CanRequestAds()) { done?.Invoke(false); return; }
            long version = ++_loadVersion;
            IsLoading = true;
            RewardedAd.Load(_unitId, new AdRequest(), (ad, error) => _post(() =>
            {
                if (version != _loadVersion) { ad?.Destroy(); return; }
                IsLoading = false;
                if (!ConsentInformation.CanRequestAds()) { ad?.Destroy(); done?.Invoke(false); return; }
                if (error != null || ad == null)
                {
                    ad?.Destroy();
                    Debug.LogWarning($"Rewarded06 load-failed code={error?.GetCode()}");
                    done?.Invoke(false);
                    return;
                }
                _ad?.Destroy();
                _ad = ad;
                Debug.Log($"Rewarded06 loaded generation={version}");
                done?.Invoke(true);
            }));
        }

        public void Show(Action earned, Action closed, Action failed)
        {
            var ad = _ad;
            _ad = null;   // one show per ad: the next one is loaded after it
            if (!ConsentInformation.CanRequestAds() || ad == null || !ad.CanShowAd())
            {
                ad?.Destroy();
                failed?.Invoke();
                return;
            }
            bool destroyed = false;
            Action destroy = () => { if (destroyed) return; destroyed = true; ad.Destroy(); };
            ad.OnAdFullScreenContentOpened += () => _post(() => Debug.Log("Rewarded06 native-opened"));
            ad.OnAdFullScreenContentClosed += () => _post(() =>
            {
                try { closed?.Invoke(); }
                finally { destroy(); }
            });
            ad.OnAdFullScreenContentFailed += error => _post(() =>
            {
                Debug.LogWarning($"Rewarded06 show-failed code={error?.GetCode()}");
                try { failed?.Invoke(); }
                finally { destroy(); }
            });
            try { ad.Show(_ => _post(earned)); }
            catch (Exception)
            {
                Debug.LogWarning("Rewarded06 show-exception");
                try { failed?.Invoke(); }
                finally { destroy(); }
            }
        }
    }
}
#endif
