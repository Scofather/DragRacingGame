/// <summary>Ad network IDs. Not secrets (they ship inside the app), but they are the owner's: fill them
/// in from the LevelPlay dashboard. Empty IDs mean no ads load.</summary>
public static class AdConfig
{
#if UNITY_IOS
    public const string LevelPlayAppKey       = "";
    public const string RewardedAdUnitId      = "";
    public const string InterstitialAdUnitId  = "";
#else
    public const string LevelPlayAppKey       = "";
    public const string RewardedAdUnitId      = "";
    public const string InterstitialAdUnitId  = "";
#endif
}
