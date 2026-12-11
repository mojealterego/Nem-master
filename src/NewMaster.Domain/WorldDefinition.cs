namespace NewMaster.Domain;

public sealed record WorldDefinition
{
    public int Id { get; }
    public string Name { get; }
    public long UnlockCost { get; }
    public long BaseSpinReward { get; }
    public int EnergyReward { get; }
    public double RewardMultiplier { get; }

    public WorldDefinition(
        int id,
        string name,
        long unlockCost,
        long baseSpinReward,
        int energyReward = 1,
        double rewardMultiplier = 1d)
    {
        if (id < 1) throw new ArgumentOutOfRangeException(nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("World name is required.", nameof(name));
        if (unlockCost < 0) throw new ArgumentOutOfRangeException(nameof(unlockCost));
        if (baseSpinReward < 0) throw new ArgumentOutOfRangeException(nameof(baseSpinReward));
        if (energyReward < 0) throw new ArgumentOutOfRangeException(nameof(energyReward));
        if (double.IsNaN(rewardMultiplier) || double.IsInfinity(rewardMultiplier) || rewardMultiplier < 0.1d)
            throw new ArgumentOutOfRangeException(nameof(rewardMultiplier));

        Id = id;
        Name = name;
        UnlockCost = unlockCost;
        BaseSpinReward = baseSpinReward;
        EnergyReward = energyReward;
        RewardMultiplier = rewardMultiplier;
    }

    public long GetScaledSpinReward()
    {
        var scaled = BaseSpinReward * RewardMultiplier;
        if (double.IsNaN(scaled) || scaled >= long.MaxValue) return long.MaxValue;
        return Math.Max(0L, (long)Math.Round(scaled, MidpointRounding.ToEven));
    }
}
