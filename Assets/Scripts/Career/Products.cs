using System.Collections.Generic;
using System.Linq;

/// <summary>What real-money purchases give. Every purchase is granted once per store transaction, so a
/// callback the store repeats (or one replayed after the app died mid-purchase) pays only once.</summary>
public static class Products
{
    public const string RemoveAds   = "remove_ads";    // non-consumable
    public const string CashSmall   = "cash_small";    // consumable
    public const string CashMedium  = "cash_medium";
    public const string CashLarge   = "cash_large";
    public const string StarterPack = "starter_pack";  // non-consumable, one time
    public const string CarPrefix   = "car_";          // non-consumable, car_<car id>, tiers 1-4

    public const int CashSmallAmount = 5000, CashMediumAmount = 30000, CashLargeAmount = 150000;
    public const int StarterPackCash = 20000;
    public const int MaxCarOffers = 3; // the shop panel has room for eight rows

    /// <summary>The key a purchase is granted once under: the store's transaction ID, or, if the store
    /// sent none, one made from the receipt. Null when there is neither, so nothing is granted.</summary>
    public static string TransactionKey(string transactionId, string receipt)
    {
        if (!string.IsNullOrEmpty(transactionId)) return transactionId;
        if (string.IsNullOrEmpty(receipt)) return null;
        return "receipt:" + ProfileCodec.Checksum(receipt) + ":" + receipt.Length;
    }

    /// <summary>Grants <paramref name="productId"/>. False, changing nothing, for a missing transaction
    /// ID, a transaction already granted, an unknown product, a second starter pack, or a car whose
    /// tier isn't unlocked yet. A restore (reinstall) grants a bought car even if the new local career hasn't unlocked it.</summary>
    public static bool Fulfill(string productId, string transactionId, bool restoring, PlayerProfile p, Catalog c)
    {
        if (string.IsNullOrEmpty(transactionId) || p.FulfilledTransactions.Contains(transactionId)) return false;
        switch (productId)
        {
            case RemoveAds:  p.RemoveAds = true; break;
            case CashSmall:  p.Cash += CashSmallAmount; break;
            case CashMedium: p.Cash += CashMediumAmount; break;
            case CashLarge:  p.Cash += CashLargeAmount; break;
            case StarterPack:
                if (p.StarterPackBought) return false;
                p.StarterPackBought = true;
                p.Cash += StarterPackCash;
                CarSpec early = FirstCarOfTier(c, 1);
                if (early != null) p.GiveCar(early);
                break;
            default:
                if (!productId.StartsWith(CarPrefix)) return false;
                string carId = productId.Substring(CarPrefix.Length);
                if (!c.HasCar(carId)) return false;
                CarSpec car = c.Car(carId);
                if (car.Tier < 1 || (!restoring && !Catalog.TierUnlocked(car.Tier, p.LadderIndex))) return false;
                p.GiveCar(car);
                break;
        }
        p.FulfilledTransactions.Add(transactionId);
        return true;
    }

    /// <summary>The shop's list, in display order, for where the player is now. Of the cars, only the
    /// best few they can use.</summary>
    public static List<string> Offered(PlayerProfile p, Catalog c)
    {
        var list = new List<string>();
        if (!p.RemoveAds) list.Add(RemoveAds);
        if (!p.StarterPackBought && p.LadderIndex >= Catalog.RivalsPerTier) list.Add(StarterPack);
        list.AddRange(c.Cars
            .Where(car => car.Tier >= 1 && Catalog.TierUnlocked(car.Tier, p.LadderIndex) && !p.OwnedCars.Contains(car.Id))
            .OrderByDescending(car => car.Tier).Take(MaxCarOffers).Select(car => CarPrefix + car.Id));
        list.Add(CashSmall); list.Add(CashMedium); list.Add(CashLarge);
        return list;
    }

    /// <summary>Every product ID to register with the stores.</summary>
    public static List<string> AllIds(Catalog c)
    {
        var list = new List<string> { RemoveAds, CashSmall, CashMedium, CashLarge, StarterPack };
        foreach (CarSpec car in c.Cars) if (car.Tier >= 1) list.Add(CarPrefix + car.Id);
        return list;
    }

    public static bool IsConsumable(string productId) =>
        productId == CashSmall || productId == CashMedium || productId == CashLarge;

    private static CarSpec FirstCarOfTier(Catalog c, int tier)
    {
        foreach (CarSpec car in c.Cars) if (car.Tier == tier) return car;
        return null;
    }
}
