using System;

/// <summary>The ads the game uses. completed(true) only when the player watched a rewarded ad to the
/// end; a closed-early, failed or unavailable ad reports false and gives nothing. If the network's
/// reward confirmation arrives after the close, completed is called again with true, so a callback
/// must grant at most once and treat false as "nothing yet".</summary>
public interface IAdService
{
    void Init(Action ready);
    bool RewardedReady { get; }
    void ShowRewarded(Action<bool> completed);
    bool InterstitialReady { get; }
    void ShowInterstitial(Action closed);
    /// <summary>True where the consent rules (EEA, UK, Switzerland) require an in-game way to change
    /// the ad consent choice.</summary>
    bool PrivacyOptionsRequired { get; }
    void ShowPrivacyOptions();
}
