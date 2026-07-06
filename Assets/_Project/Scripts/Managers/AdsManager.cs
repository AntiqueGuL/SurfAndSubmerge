using System;
using UnityEngine;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;
#if GOOGLE_MOBILE_ADS
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// Google AdMob behind the <see cref="IAdsManager"/> facade: bottom banner, frequency-capped
    /// interstitials and callback-based rewarded ads, each auto-reloading after use or failure.
    /// Initialization runs Google's UMP consent flow first — the GDPR form shows where required
    /// and the SDK only starts once ads may be requested; settings can reopen the form via
    /// <see cref="ShowPrivacyOptionsForm"/>. Without the Google Mobile Ads SDK (define
    /// <c>GOOGLE_MOBILE_ADS</c>, automatic for the UPM package) it compiles as a logging stub
    /// that grants rewarded callbacks immediately, so the game stays playable in the editor.
    /// Google's test ad units are the serialized defaults — replace them before release.
    /// </summary>
    public sealed class AdsManager : MonoSingleton<AdsManager>, IAdsManager
    {
        [Header("Ad units — Android (Google test ids by default)")]
        [SerializeField] private string _androidBanner = "ca-app-pub-3940256099942544/6300978111";
        [SerializeField] private string _androidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        [SerializeField] private string _androidRewarded = "ca-app-pub-3940256099942544/5224354917";

        [Header("Ad units — iOS (Google test ids by default)")]
        [SerializeField] private string _iosBanner = "ca-app-pub-3940256099942544/2934735716";
        [SerializeField] private string _iosInterstitial = "ca-app-pub-3940256099942544/4411468910";
        [SerializeField] private string _iosRewarded = "ca-app-pub-3940256099942544/1712485313";

        [Header("Interstitial policy")]
        [Tooltip("Finished runs needed between two interstitials.")]
        [SerializeField, Min(1)] private int _runsPerInterstitial = 3;
        [Tooltip("Minimum seconds between two interstitials.")]
        [SerializeField, Min(0f)] private float _interstitialCooldown = 120f;

        [Tooltip("Seconds before retrying a failed ad load.")]
        [SerializeField, Min(5f)] private float _loadRetryDelay = 30f;

        [Header("Consent (UMP)")]
        [Tooltip("Tag users as under the age of consent (GDPR child rules).")]
        [SerializeField] private bool _tagForUnderAgeOfConsent;

        [Tooltip("DEV ONLY: force EEA geography so the GDPR form shows while testing. Turn off for release.")]
        [SerializeField] private bool _debugForceEeaGeography;

        [Tooltip("DEV ONLY: UMP test device hashed ids (the device log prints yours on first run).")]
        [SerializeField] private string[] _debugTestDeviceIds;

        private int _runsSinceInterstitial;
        private float _lastInterstitialTime = float.NegativeInfinity;

        public bool IsInitialized { get; private set; }

#if UNITY_IOS
        private string BannerId => _iosBanner;
        private string InterstitialId => _iosInterstitial;
        private string RewardedId => _iosRewarded;
#else
        private string BannerId => _androidBanner;
        private string InterstitialId => _androidInterstitial;
        private string RewardedId => _androidRewarded;
#endif

        protected override void OnAwake()
        {
            ServiceLocator.Register<IAdsManager>(this);
        }

        private void Start() => Initialize();

        /// <summary>The ad-free purchase silences banners and interstitials; rewarded ads stay.</summary>
        private static bool AdFree =>
            ServiceLocator.TryGet<IIapManager>(out var iap) && iap.IsAdFree;

        public bool TryShowInterstitialAfterRun()
        {
            if (AdFree)
                return false;

            _runsSinceInterstitial++;
            if (_runsSinceInterstitial < _runsPerInterstitial ||
                Time.unscaledTime - _lastInterstitialTime < _interstitialCooldown)
                return false;

            if (!ShowInterstitialInternal())
                return false; // not loaded yet — the counters keep accruing for the next run

            _runsSinceInterstitial = 0;
            _lastInterstitialTime = Time.unscaledTime;
            return true;
        }

        public void ShowInterstitial()
        {
            if (ShowInterstitialInternal())
            {
                _runsSinceInterstitial = 0;
                _lastInterstitialTime = Time.unscaledTime;
            }
        }

#if GOOGLE_MOBILE_ADS
        private BannerView _banner;
        private InterstitialAd _interstitial;
        private RewardedAd _rewarded;
        private bool _bannerWanted;
        private bool _rewardEarned;
        private bool _consentFlowStarted;
        private Action _onRewarded;
        private Action _onSkipped;

        public bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();

        public bool IsPrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        // ---------- Consent (UMP) ----------

        public void Initialize()
        {
            if (IsInitialized || _consentFlowStarted)
                return;

            _consentFlowStarted = true;

            // Keeps every SDK callback on the Unity main thread (requires plugin v8+).
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            var parameters = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = _tagForUnderAgeOfConsent,
                ConsentDebugSettings = BuildConsentDebugSettings()
            };

            ConsentInformation.Update(parameters, updateError =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning($"[AdsManager] Consent update failed: {updateError.Message}");
                    _consentFlowStarted = false; // allow a retry via Initialize()

                    // A previous session's consent may still allow ads.
                    if (ConsentInformation.CanRequestAds)
                        InitializeMobileAds();
                    return;
                }

                // Shows the GDPR form only where required; otherwise calls back immediately.
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null)
                        Debug.LogWarning($"[AdsManager] Consent form failed: {formError.Message}");

                    if (ConsentInformation.CanRequestAds)
                        InitializeMobileAds();
                });
            });
        }

        public void ShowPrivacyOptionsForm() =>
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null)
                {
                    Debug.LogWarning($"[AdsManager] Privacy options form failed: {error.Message}");
                    return;
                }

                // Consent may have just been granted for the first time.
                if (ConsentInformation.CanRequestAds)
                    InitializeMobileAds();
            });

        private ConsentDebugSettings BuildConsentDebugSettings()
        {
            bool hasTestDevices = _debugTestDeviceIds != null && _debugTestDeviceIds.Length > 0;
            if (!_debugForceEeaGeography && !hasTestDevices)
                return null;

            var testDeviceIds = new List<string>();
            if (hasTestDevices)
                foreach (var id in _debugTestDeviceIds)
                    if (!string.IsNullOrEmpty(id))
                        testDeviceIds.Add(id);

            return new ConsentDebugSettings
            {
                DebugGeography = _debugForceEeaGeography ? DebugGeography.EEA : DebugGeography.Disabled,
                TestDeviceHashedIds = testDeviceIds
            };
        }

        private void InitializeMobileAds()
        {
            if (IsInitialized)
                return;

            MobileAds.Initialize(_ =>
            {
                IsInitialized = true;
                LoadInterstitial();
                LoadRewarded();
                if (_bannerWanted)
                    ShowBanner(); // banner was requested before init completed
            });
        }

        // ---------- Banner ----------

        public void ShowBanner()
        {
            if (AdFree)
                return;

            _bannerWanted = true;
            if (!IsInitialized)
                return;

            if (_banner == null)
            {
                _banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
                _banner.LoadAd(new AdRequest());
            }
            else
            {
                _banner.Show();
            }
        }

        public void HideBanner()
        {
            _bannerWanted = false;
            _banner?.Hide();
        }

        // ---------- Interstitial ----------

        private bool ShowInterstitialInternal()
        {
            if (AdFree || _interstitial == null || !_interstitial.CanShowAd())
                return false;

            _interstitial.Show();
            return true;
        }

        private void LoadInterstitial()
        {
            _interstitial?.Destroy();
            _interstitial = null;

            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[AdsManager] Interstitial load failed: {error}");
                    Invoke(nameof(LoadInterstitial), _loadRetryDelay);
                    return;
                }

                _interstitial = ad;
                ad.OnAdFullScreenContentClosed += LoadInterstitial;
                ad.OnAdFullScreenContentFailed += _ => LoadInterstitial();
            });
        }

        // ---------- Rewarded ----------

        public void ShowRewarded(Action onRewarded, Action onSkipped = null)
        {
            if (_rewarded == null || !_rewarded.CanShowAd())
            {
                onSkipped?.Invoke();
                return;
            }

            _onRewarded = onRewarded;
            _onSkipped = onSkipped;
            _rewardEarned = false;
            _rewarded.Show(_ => _rewardEarned = true);
        }

        private void LoadRewarded()
        {
            _rewarded?.Destroy();
            _rewarded = null;

            RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[AdsManager] Rewarded load failed: {error}");
                    Invoke(nameof(LoadRewarded), _loadRetryDelay);
                    return;
                }

                _rewarded = ad;
                ad.OnAdFullScreenContentClosed += OnRewardedClosed;
                ad.OnAdFullScreenContentFailed += _ => OnRewardedClosed();
            });
        }

        private void OnRewardedClosed()
        {
            var callback = _rewardEarned ? _onRewarded : _onSkipped;
            _rewardEarned = false;
            _onRewarded = null;
            _onSkipped = null;

            callback?.Invoke();
            LoadRewarded();
        }

        protected override void OnDestroy()
        {
            if (IsOwner)
            {
                _banner?.Destroy();
                _interstitial?.Destroy();
                _rewarded?.Destroy();
                ServiceLocator.Unregister<IAdsManager>();
            }
            base.OnDestroy();
        }
#else
        // ---------- SDK not present: logging stub so the game runs in-editor ----------

        public bool IsRewardedReady => true;
        public bool IsPrivacyOptionsRequired => false;

        public void Initialize()
        {
            if (IsInitialized)
                return;

            IsInitialized = true;
            Debug.Log("[AdsManager] Google Mobile Ads SDK not present — running as a stub.");
        }

        public void ShowPrivacyOptionsForm() => Debug.Log("[AdsManager] ShowPrivacyOptionsForm (stub)");

        public void ShowBanner()
        {
            if (!AdFree)
                Debug.Log("[AdsManager] ShowBanner (stub)");
        }

        public void HideBanner() => Debug.Log("[AdsManager] HideBanner (stub)");

        private bool ShowInterstitialInternal()
        {
            if (AdFree)
                return false;

            Debug.Log("[AdsManager] ShowInterstitial (stub)");
            return true;
        }

        public void ShowRewarded(Action onRewarded, Action onSkipped = null)
        {
            Debug.Log("[AdsManager] ShowRewarded (stub) -> granting reward");
            onRewarded?.Invoke();
        }

        protected override void OnDestroy()
        {
            if (IsOwner)
                ServiceLocator.Unregister<IAdsManager>();
            base.OnDestroy();
        }
#endif
    }
}
