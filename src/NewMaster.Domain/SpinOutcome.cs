namespace NewMaster.Domain;

public enum SpinOutcomeType
{
    Nothing,
    Coins,
    Energy,
    VillageProgress,
    Jackpot
}

public sealed class SpinOutcome
{
    private readonly string[] _slots;

    public IReadOnlyList<string> Slots => Array.AsReadOnly(_slots);
    public SpinOutcomeType Type { get; }
    public long Coins { get; }
    public int Energy { get; }
    public int VillageProgress { get; }

    public SpinOutcome(
        IEnumerable<string> slots,
        SpinOutcomeType type,
        long coins = 0,
        int energy = 0,
        int villageProgress = 0)
    {
        ArgumentNullException.ThrowIfNull(slots);
        if (coins < 0) throw new ArgumentOutOfRangeException(nameof(coins));
        if (energy < 0) throw new ArgumentOutOfRangeException(nameof(energy));
        if (villageProgress < 0) throw new ArgumentOutOfRangeException(nameof(villageProgress));

        _slots = slots.ToArray();
        if (_slots.Length != 3 || _slots.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("A spin outcome must contain exactly three non-empty symbols.", nameof(slots));

        var rewardsAreConsistent = type switch
        {
            SpinOutcomeType.Nothing => coins == 0 && energy == 0 && villageProgress == 0,
            SpinOutcomeType.Coins =>
                coins >= SpinRules.MinimumCoinReward && energy == 0 && villageProgress == 0,
            SpinOutcomeType.Jackpot =>
                coins >= SpinRules.MinimumJackpotReward && energy == 0 && villageProgress == 0,
            SpinOutcomeType.Energy => coins == 0 && energy > 0 && villageProgress == 0,
            SpinOutcomeType.VillageProgress => coins == 0 && energy == 0 && villageProgress > 0,
            _ => false
        };

        if (!rewardsAreConsistent)
            throw new ArgumentException("Spin outcome type and reward payload must describe exactly one valid reward channel.", nameof(type));

        Type = type;
        Coins = coins;
        Energy = energy;
        VillageProgress = villageProgress;
    }
}
