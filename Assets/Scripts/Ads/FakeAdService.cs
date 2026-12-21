using System;
using UnityEngine;

/// <summary>Editor stand-in for real ads. Flip the statics (e.g. from the Immediate window or a debug
/// script) to try the not-ready and closed-early paths.</summary>
public sealed class FakeAdService : IAdService
{
    public static bool Ready = true;
    public static bool WatchToEnd = true;
    public static bool PrivacyRequired = true;

    public void Init(Action ready) => ready();
    public bool RewardedReady => Ready;
    public bool InterstitialReady => Ready;

    public void ShowRewarded(Action<bool> completed)
    {
        Debug.Log("[FakeAds] rewarded ad " + (WatchToEnd ? "watched" : "closed early"));
        completed(Ready && WatchToEnd);
    }

    public void ShowInterstitial(Action closed)
    {
        Debug.Log("[FakeAds] interstitial");
        closed();
    }

    public bool PrivacyOptionsRequired => PrivacyRequired;
    public void ShowPrivacyOptions() => Debug.Log("[FakeAds] privacy options form");
}
