using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// SDK-agnostic ads facade. Gameplay depends only on this contract, so the concrete
    /// ad network (AdMob, LevelPlay, …) can change without touching game code.
    /// </summary>
    public interface IAdsManager : IGameService
    {
        bool IsInitialized { get; }
        bool IsRewardedReady { get; }

        /// <summary>
        /// Runs the consent flow (GDPR form where required) and then starts the ad SDK.
        /// Safe to call again; it no-ops once initialized.
        /// </summary>
        void Initialize();

        /// <summary>True when regulations require a privacy-options entry in the settings menu.</summary>
        bool IsPrivacyOptionsRequired { get; }

        /// <summary>Reopens the consent/privacy options form (wire to the settings button).</summary>
        void ShowPrivacyOptionsForm();

        void ShowBanner();
        void HideBanner();
        void ShowInterstitial();

        /// <summary>
        /// Reports a finished run and shows an interstitial only when the frequency policy
        /// (every Nth run, plus a cooldown) allows it. Returns true if an ad was shown.
        /// </summary>
        bool TryShowInterstitialAfterRun();

        void ShowRewarded(Action onRewarded, Action onSkipped = null);
    }
}
