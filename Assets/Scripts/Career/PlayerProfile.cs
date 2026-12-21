using System.Collections.Generic;

/// <summary>Everything the player has earned. Saved by ProfileCodec; changed only through its methods,
/// <see cref="CareerSession"/> and Products.</summary>
public sealed class PlayerProfile
{
    public int Cash;
    public string CurrentCarId;
    public List<string> OwnedCars = new List<string>();
    public Dictionary<string, int[]> Levels = new Dictionary<string, int[]>();
    public int LadderIndex;               // rivals beaten so far, counted across all tiers
    public bool RemoveAds;
    public bool StarterPackBought;
    public int Sessions;
    public int RacesSinceInterstitial;
    public bool NitroBonusNextRace;       // watched the nitro ad; used up by the next finished race
    public HashSet<string> FulfilledTransactions = new HashSet<string>();

    public static PlayerProfile NewGame(CarSpec starter)
    {
        var p = new PlayerProfile { CurrentCarId = starter.Id };
        p.OwnedCars.Add(starter.Id);
        p.Levels[starter.Id] = new int[5];
        return p;
    }

    public int[] LevelsFor(string carId)
    {
        if (!Levels.TryGetValue(carId, out var levels)) Levels[carId] = levels = new int[5];
        return levels;
    }

    public bool TryBuyUpgrade(UpgradeKind kind, CarSpec car)
    {
        if (!OwnedCars.Contains(car.Id)) return false;
        int[] levels = LevelsFor(car.Id);
        int next = levels[(int)kind] + 1;
        if (next > Tuning.MaxLevel) return false;
        int cost = Tuning.UpgradeCost(car.Tier, next);
        if (Cash < cost) return false;
        Cash -= cost;
        levels[(int)kind] = next;
        return true;
    }

    public bool TryBuyCar(CarSpec car, bool unlocked)
    {
        if (!unlocked || OwnedCars.Contains(car.Id) || Cash < car.Price) return false;
        Cash -= car.Price;
        GiveCar(car);
        return true;
    }

    /// <summary>Drives an owned car. Refused for a car the player doesn't own.</summary>
    public bool TrySelectCar(string carId)
    {
        if (!OwnedCars.Contains(carId)) return false;
        CurrentCarId = carId;
        return true;
    }

    /// <summary>Adds a car without charging (car purchases and the starter pack) and drives it.</summary>
    public void GiveCar(CarSpec car)
    {
        if (!OwnedCars.Contains(car.Id)) OwnedCars.Add(car.Id);
        LevelsFor(car.Id);
        CurrentCarId = car.Id;
    }
}
