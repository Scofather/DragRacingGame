/// <summary>When ads may appear and what the rewarded ones give. Full-screen (interstitial) ads only
/// between races, never in a player's first session, at most one per 3 races and 2 minutes, and never
/// after Remove Ads. Rewarded ads are always the player's choice.</summary>
public static class AdPolicy
{
    public const int    RacesBetweenInterstitials = 3;
    public const double SecondsBetweenAds         = 120;
    public const float  NitroBonusFactor          = 1.5f;

    public static bool CanShowInterstitial(PlayerProfile p, double secondsSinceLastAd) =>
        !p.RemoveAds
        && p.Sessions > 1
        && p.RacesSinceInterstitial >= RacesBetweenInterstitials
        && secondsSinceLastAd >= SecondsBetweenAds;

    public static void RecordInterstitial(PlayerProfile p) => p.RacesSinceInterstitial = 0;

    /// <summary>Rewarded "double winnings": pays the race's cash again, once per race.</summary>
    public static bool TryDoubleWinnings(PlayerProfile p, RaceReward r)
    {
        if (r.Doubled) return false;
        r.Doubled = true;
        p.Cash += r.Cash;
        return true;
    }
}
