using System;
using System.Collections.Generic;

/// <summary>The cars and the rival ladder. Rivals are in ladder order; rival i belongs to tier
/// i / RivalsPerTier, and the last rival of each tier is its boss.</summary>
public sealed partial class Catalog
{
    public const int RivalsPerTier = 10;

    public readonly IReadOnlyList<CarSpec>   Cars;
    public readonly IReadOnlyList<RivalSpec> Rivals;
    private readonly Dictionary<string, CarSpec> byId = new Dictionary<string, CarSpec>();

    public Catalog(IReadOnlyList<CarSpec> cars, IReadOnlyList<RivalSpec> rivals)
    {
        Cars = cars; Rivals = rivals;
        foreach (var c in cars) byId[c.Id] = c;
    }

    public CarSpec Car(string id) =>
        byId.TryGetValue(id, out var c) ? c : throw new KeyNotFoundException("No car with id " + id);

    public bool HasCar(string id) => byId.ContainsKey(id);

    /// <summary>Tier 0 is open from the start; tier n opens once the boss ending tier n-1 is beaten.</summary>
    public static bool TierUnlocked(int tier, int ladderIndex) => ladderIndex >= tier * RivalsPerTier;
}
