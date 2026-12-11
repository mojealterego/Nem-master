namespace NewMaster.Domain;

public static class SpinRules
{
    internal const long MinimumCoinReward = 250L;
    internal const long MinimumJackpotReward = 1000L;

    public static SpinOutcome Resolve(
        IReadOnlyList<string> slots,
        long baseReward,
        int energyReward = 0)
    {
        ArgumentNullException.ThrowIfNull(slots);

        var stableSlots = slots.ToArray();
        if (stableSlots.Length != 3 || stableSlots.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("New Master spin requires exactly three non-empty symbols.", nameof(slots));
        if (energyReward < 0)
            throw new ArgumentOutOfRangeException(nameof(energyReward));

        var safeBaseReward = Math.Max(0L, baseReward);

        if (stableSlots[0] == stableSlots[1] && stableSlots[1] == stableSlots[2])
        {
            var jackpotReward = safeBaseReward > long.MaxValue / 5L
                ? long.MaxValue
                : safeBaseReward * 5L;

            return new SpinOutcome(stableSlots, SpinOutcomeType.Jackpot, coins: Math.Max(MinimumJackpotReward, jackpotReward));
        }

        if (stableSlots[0] == "Coin" && stableSlots[1] == "Coin")
            return new SpinOutcome(stableSlots, SpinOutcomeType.Coins, coins: Math.Max(MinimumCoinReward, safeBaseReward));

        if (stableSlots[0] == "Energy" && stableSlots[1] == "Energy")
            return new SpinOutcome(stableSlots, SpinOutcomeType.Energy, energy: Math.Max(1, energyReward));

        if (stableSlots[0] == "Hammer" && stableSlots[1] == "Hammer")
            return new SpinOutcome(stableSlots, SpinOutcomeType.VillageProgress, villageProgress: 1);

        return new SpinOutcome(stableSlots, SpinOutcomeType.Nothing);
    }
}
