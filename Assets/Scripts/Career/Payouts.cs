using System;

/// <summary>Cash for a race. A loss still pays, so a player is never stuck with nothing to spend.</summary>
public static class Payouts
{
    public const float LossShare = 0.4f;
    public const int   PerfectShiftBonusPerTier = 25;

    public static int For(RivalSpec rival, int tier, bool won, int perfectShifts)
    {
        int basePay = won ? rival.WinReward : (int)Math.Round(rival.WinReward * LossShare);
        return basePay + PerfectShiftBonusPerTier * (tier + 1) * Math.Max(0, perfectShifts);
    }
}
