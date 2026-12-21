using UnityEngine;

/// <summary>Picks the ad service for this build and remembers when the last ad showed.
/// DRAG_ADS (scripting define, set once the LevelPlay and Google Mobile Ads packages are installed)
/// selects the real ads; otherwise the editor gets a fake and a player build shows no ads at all.</summary>
public static class Ads
{
    private static double lastAdTime;

    public static IAdService Service { get; private set; }

    public static void Init()
    {
        if (Service != null) return;
#if DRAG_ADS
        Service = new LevelPlayAdService();
#elif UNITY_EDITOR
        Service = new FakeAdService();
#else
        Service = new NoAdService();
#endif
        Service.Init(() => { });
    }

    public static double SecondsSinceLastAd => Time.realtimeSinceStartupAsDouble - lastAdTime;
    public static void MarkShown() => lastAdTime = Time.realtimeSinceStartupAsDouble;
}

/// <summary>A build without the ad packages: never ready, so ad buttons stay hidden.</summary>
public sealed class NoAdService : IAdService
{
    public void Init(System.Action ready) => ready();
    public bool RewardedReady => false;
    public void ShowRewarded(System.Action<bool> completed) => completed(false);
    public bool InterstitialReady => false;
    public void ShowInterstitial(System.Action closed) => closed();
    public bool PrivacyOptionsRequired => false;
    public void ShowPrivacyOptions() { }
}
