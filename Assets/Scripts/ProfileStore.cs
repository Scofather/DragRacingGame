using UnityEngine;

/// <summary>Keeps the player's career in PlayerPrefs. Two slots: <c>Profile</c> and <c>Profile.bak</c>,
/// the previous save, so a damaged write still leaves the last good one. Holds the loaded career across
/// scene reloads (each race reloads the scene).</summary>
public static class ProfileStore
{
    private const string Key = "Profile", BackupKey = "Profile.bak";
    private static CareerSession session;

    /// <summary>The career, loaded on first use in this app run (which counts as a new session).</summary>
    public static CareerSession Session
    {
        get
        {
            if (session == null)
            {
                var profile = Load();
                profile.Sessions++;
                session = new CareerSession(Catalog.Default, profile);
                Save();
            }
            return session;
        }
    }

    public static PlayerProfile Load()
    {
        if (TryLoad(Key, out var p) || TryLoad(BackupKey, out p)) return p;
        if (PlayerPrefs.HasKey(Key)) Debug.LogWarning("Saved career could not be read; starting a new one.");
        return PlayerProfile.NewGame(Catalog.Default.Cars[0]);
    }

    public static void Save()
    {
        if (session == null) return;
        string old = PlayerPrefs.GetString(Key, null);
        if (!string.IsNullOrEmpty(old)) PlayerPrefs.SetString(BackupKey, old);
        PlayerPrefs.SetString(Key, ProfileCodec.Encode(session.Profile));
        PlayerPrefs.Save();
    }

    private static bool TryLoad(string key, out PlayerProfile profile)
    {
        profile = null;
        return PlayerPrefs.HasKey(key)
            && ProfileCodec.TryDecode(PlayerPrefs.GetString(key), out profile)
            && KnowsEveryCar(profile);
    }

    // A save naming a car this build doesn't have (e.g. after a content change) isn't usable as is.
    private static bool KnowsEveryCar(PlayerProfile p)
    {
        foreach (string id in p.OwnedCars) if (!Catalog.Default.HasCar(id)) return false;
        return true;
    }
}
