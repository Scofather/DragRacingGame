using System.Collections.Generic;
using System.Linq;

/// <summary>The save slots: <c>Profile</c>, <c>Profile.bak</c> (the last good save before it) and
/// <c>Profile.unread</c>, where a save this build can't read is kept rather than overwritten, so a
/// later fix can still recover it.</summary>
public sealed class ProfileSlots
{
    public const string Key = "Profile", BackupKey = "Profile.bak", UnreadKey = "Profile.unread";

    private readonly IKeyValueStore store;
    private readonly Catalog catalog;

    public ProfileSlots(IKeyValueStore store, Catalog catalog)
    {
        this.store = store;
        this.catalog = catalog;
    }

    /// <summary>The saved career, else the backup, else a new game.</summary>
    public PlayerProfile Load()
    {
        if (TryRead(Key, out var p) || TryRead(BackupKey, out p)) return p;
        string unread = store.Get(Key);
        if (!string.IsNullOrEmpty(unread) && string.IsNullOrEmpty(store.Get(UnreadKey)))
        {
            store.Set(UnreadKey, unread);
            store.Flush();
        }
        return PlayerProfile.NewGame(catalog.Cars[0]);
    }

    public void Save(PlayerProfile profile)
    {
        string old = store.Get(Key);
        if (!string.IsNullOrEmpty(old) && ProfileCodec.TryDecode(old, out _)) store.Set(BackupKey, old);
        store.Set(Key, ProfileCodec.Encode(profile));
        store.Flush();
    }

    private bool TryRead(string key, out PlayerProfile profile)
    {
        profile = null;
        string text = store.Get(key);
        if (string.IsNullOrEmpty(text) || !ProfileCodec.TryDecode(text, out profile)) return false;
        DropUnknownCars(profile);
        return true;
    }

    // A car removed from the catalog in an update is dropped; the rest of the career stays.
    private void DropUnknownCars(PlayerProfile p)
    {
        p.OwnedCars.RemoveAll(id => !catalog.HasCar(id));
        foreach (string id in p.Levels.Keys.Where(id => !catalog.HasCar(id)).ToList()) p.Levels.Remove(id);
        string starter = catalog.Cars[0].Id;
        if (p.OwnedCars.Count == 0) p.OwnedCars.Add(starter);
        if (!p.OwnedCars.Contains(p.CurrentCarId)) p.CurrentCarId = p.OwnedCars[0];
        p.LevelsFor(p.CurrentCarId);
    }
}
