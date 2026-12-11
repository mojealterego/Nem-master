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
        if (slots.Count != 3 || slots.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("New Master spin requires exactly three non-empty symbols.", nameof(slots));
        if (energyReward < 0)
            throw new ArgumentOutOfRangeException(nameof(energyReward));

        var safeBaseReward = Math.Max(0L, baseReward);

        if (slots[0] == slots[1] && slots[1] == slots[2])
        {
            var jackpotReward = safeBaseReward > long.MaxValue / 5L
                ? long.MaxValue
                : safeBaseReward * 5L;

            return new SpinOutcome(slots, SpinOutcomeType.Jackpot, coins: Math.Max(MinimumJackpotReward, jackpotReward));
        }

        if (slots[0] == "Coin" && slots[1] == "Coin")
            return new SpinOutcome(slots, SpinOutcomeType.Coins, coins: Math.Max(MinimumCoinReward, safeBaseReward));

        if (slots[0] == "Energy" && slots[1] == "Energy")
            return new SpinOutcome(slots, SpinOutcomeType.Energy, energy: Math.Max(1, energyReward));

        if (slots[0] == "Hammer" && slots[1] == "Hammer")
            return new SpinOutcome(slots, SpinOutcomeType.VillageProgress, villageProgress: 1);

        return new SpinOutcome(slots, SpinOutcomeType.Nothing);
    }
}
