using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>The career rules between races: who's next, what both cars are, and what a result pays.
/// A race is started, then either finished (a red-light foul finishes as a loss) or abandoned
/// (app quit or backgrounded), which gives nothing and costs nothing.</summary>
public sealed class CareerSession
{
    public readonly Catalog Catalog;
    public readonly PlayerProfile Profile;
    public bool RaceInProgress { get; private set; }
    /// <summary>Set by the rewarded nitro ad: the next finished race runs with a bigger tank. Kept in
    /// the profile so it survives the app being closed.</summary>
    public bool NitroBonusNextRace
    {
        get => Profile.NitroBonusNextRace;
        set => Profile.NitroBonusNextRace = value;
    }
    private int raceIndex;

    public CareerSession(Catalog catalog, PlayerProfile profile)
    {
        Catalog = catalog; Profile = profile;
    }

    /// <summary>The first unbeaten rival, or the last boss once the ladder is finished.</summary>
    public int NextRivalIndex => Math.Min(Profile.LadderIndex, Catalog.Rivals.Count - 1);
    public RivalSpec NextRival => Catalog.Rivals[NextRivalIndex];
    public RivalSpec RivalAt(int index) => Catalog.Rivals[index];
    public CarSpec CurrentCar => Catalog.Car(Profile.CurrentCarId);

    public int Tier(RivalSpec r) => Catalog.Car(r.CarId).Tier;
    public bool CarUnlocked(CarSpec c) => Catalog.TierUnlocked(c.Tier, Profile.LadderIndex);

    /// <summary>The cars the player doesn't own, by tier, then catalog order.</summary>
    public List<CarSpec> CarsForSale() =>
        Catalog.Cars.Where(c => !Profile.OwnedCars.Contains(c.Id)).OrderBy(c => c.Tier).ToList();

    /// <summary>Where the garage starts in <see cref="CarsForSale"/>: the first car a tier above the
    /// current one, or 0 if there is none.</summary>
    public int SuggestedCarIndex() => Math.Max(0, CarsForSale().FindIndex(c => c.Tier > CurrentCar.Tier));

    public RaceSetup StartRace() => StartRace(NextRivalIndex);

    /// <summary>Races rival <paramref name="rivalIndex"/>: the next one, or any already beaten.</summary>
    public RaceSetup StartRace(int rivalIndex)
    {
        if (rivalIndex < 0 || rivalIndex > NextRivalIndex)
            throw new ArgumentOutOfRangeException(nameof(rivalIndex), "Rival not reached yet");
        RivalSpec rival = Catalog.Rivals[rivalIndex];
        raceIndex = rivalIndex;
        RaceInProgress = true;
        CarStats player = Tuning.Compute(CurrentCar, Profile.LevelsFor(Profile.CurrentCarId));
        if (NitroBonusNextRace) player.NitroCapacity *= AdPolicy.NitroBonusFactor;
        return new RaceSetup
        {
            Player        = player,
            Rival         = Tuning.Compute(Catalog.Car(rival.CarId), rival.Levels),
            RivalReaction = rival.Reaction,
            RivalSkill    = rival.Skill,
            WeatherGrip   = rival.WeatherGrip,
            RivalSpec     = rival,
            RivalIndex    = rivalIndex,
        };
    }

    public RaceReward FinishRace(bool won, int perfectShifts)
    {
        if (!RaceInProgress) throw new InvalidOperationException("No race in progress");
        RaceInProgress = false;
        NitroBonusNextRace = false; // kept through an abandoned race, used up by a finished one
        RivalSpec rival = Catalog.Rivals[raceIndex];
        var reward = new RaceReward
        {
            Won            = won,
            Cash           = Payouts.For(rival, Tier(rival), won, perfectShifts),
            BeatBoss       = won && rival.IsBoss,
            AdvancedLadder = won && raceIndex == Profile.LadderIndex,
        };
        Profile.Cash += reward.Cash;
        if (reward.AdvancedLadder) Profile.LadderIndex++;
        Profile.RacesSinceInterstitial++;
        return reward;
    }

    public void AbandonRace() => RaceInProgress = false;
}
