using UnityEngine;

/// <summary>Keeps the player's career in PlayerPrefs (slot rules in <see cref="ProfileSlots"/>) and holds
/// the loaded career across scene reloads (each race reloads the scene).</summary>
public static class ProfileStore
{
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

    private static readonly ProfileSlots Slots = new ProfileSlots(new PlayerPrefsStore(), Catalog.Default);

    public static PlayerProfile Load() => Slots.Load();

    public static void Save()
    {
        if (session != null) Slots.Save(session.Profile);
    }

    private sealed class PlayerPrefsStore : IKeyValueStore
    {
        public string Get(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        public void Set(string key, string value) => PlayerPrefs.SetString(key, value);
        public void Flush() => PlayerPrefs.Save();
    }
}
