using System.Collections.Generic;
using NUnit.Framework;

public class ProfileSlotsTests
{
    private sealed class MemoryStore : IKeyValueStore
    {
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        public string Get(string key) => Values.TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string value) => Values[key] = value;
        public void Flush() { }
    }

    private static readonly Catalog C = Catalog.Default;

    private static PlayerProfile Earned()
    {
        var p = PlayerProfile.NewGame(C.Cars[0]);
        p.Cash = 4321;
        p.LadderIndex = 12;
        p.FulfilledTransactions.Add("GPA.7");
        return p;
    }

    [Test]
    public void SaveWithARemovedCarKeepsTheRestOfTheCareer()
    {
        var store = new MemoryStore();
        var p = Earned();
        p.OwnedCars.Add("retired_car");
        p.LevelsFor("retired_car")[0] = 2;
        p.CurrentCarId = "retired_car";
        store.Set(ProfileSlots.Key, ProfileCodec.Encode(p));

        var loaded = new ProfileSlots(store, C).Load();

        Assert.That(loaded.Cash, Is.EqualTo(4321));
        Assert.That(loaded.LadderIndex, Is.EqualTo(12));
        Assert.That(loaded.FulfilledTransactions, Does.Contain("GPA.7"));
        Assert.That(loaded.OwnedCars, Is.EqualTo(new[] { C.Cars[0].Id }));
        Assert.That(loaded.CurrentCarId, Is.EqualTo(C.Cars[0].Id));
        Assert.That(loaded.Levels.ContainsKey("retired_car"), Is.False);
    }

    [Test]
    public void SaveFromBeforeTheApexCarsLoads()
    {
        var store = new MemoryStore();
        var p = Earned();
        p.GiveCar(C.Car("kestrel_r"));
        p.LevelsFor("kestrel_r")[(int)UpgradeKind.Tyres] = 3;
        store.Set(ProfileSlots.Key, ProfileCodec.Encode(p));

        var loaded = new ProfileSlots(store, C).Load();

        Assert.That(loaded.Cash, Is.EqualTo(4321));
        Assert.That(loaded.LadderIndex, Is.EqualTo(12));
        Assert.That(loaded.OwnedCars, Is.EqualTo(new[] { "street_coupe", "kestrel_r" }));
        Assert.That(loaded.LevelsFor("kestrel_r"), Is.EqualTo(new[] { 0, 0, 3, 0, 0 }));
    }

    [Test]
    public void UnreadableSaveIsKeptAsideNotOverwritten()
    {
        var store = new MemoryStore();
        store.Set(ProfileSlots.Key, "v=99\ncash=5\nsum=bad\n");
        var slots = new ProfileSlots(store, C);

        var fresh = slots.Load();
        slots.Save(fresh);
        slots.Save(fresh);

        Assert.That(store.Get(ProfileSlots.UnreadKey), Is.EqualTo("v=99\ncash=5\nsum=bad\n"));
    }

    [Test]
    public void BackupIsUsedWhenTheMainSlotIsDamaged()
    {
        var store = new MemoryStore();
        store.Set(ProfileSlots.Key, "garbage");
        store.Set(ProfileSlots.BackupKey, ProfileCodec.Encode(Earned()));

        Assert.That(new ProfileSlots(store, C).Load().Cash, Is.EqualTo(4321));
    }

    [Test]
    public void SavingOverADamagedMainSlotKeepsTheGoodBackup()
    {
        var store = new MemoryStore();
        string good = ProfileCodec.Encode(Earned());
        store.Set(ProfileSlots.Key, "garbage");
        store.Set(ProfileSlots.BackupKey, good);
        var slots = new ProfileSlots(store, C);

        slots.Save(slots.Load());

        Assert.That(store.Get(ProfileSlots.BackupKey), Is.EqualTo(good));
    }
}
