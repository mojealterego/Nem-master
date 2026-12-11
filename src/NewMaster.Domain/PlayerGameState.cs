namespace NewMaster.Domain;

public sealed class PlayerGameState
{
    public long Coins { get; private set; }
    public int Energy { get; private set; }
    public int CurrentWorldId { get; private set; }
    public int CurrentVillageLevel { get; private set; }

    public PlayerGameState(long coins = 0, int energy = 10, int currentWorldId = 1, int currentVillageLevel = 1)
    {
        if (coins < 0) throw new ArgumentOutOfRangeException(nameof(coins));
        if (energy < 0) throw new ArgumentOutOfRangeException(nameof(energy));
        if (currentWorldId < 1) throw new ArgumentOutOfRangeException(nameof(currentWorldId));
        if (currentVillageLevel < 1) throw new ArgumentOutOfRangeException(nameof(currentVillageLevel));

        Coins = coins;
        Energy = energy;
        CurrentWorldId = currentWorldId;
        CurrentVillageLevel = currentVillageLevel;
    }

    internal long AddCoins(long amount)
    {
        if (amount <= 0) return 0;
        var granted = Math.Min(amount, long.MaxValue - Coins);
        Coins += granted;
        return granted;
    }

    internal bool SpendCoins(long amount)
    {
        if (amount < 0 || Coins < amount) return false;
        Coins -= amount;
        return true;
    }

    internal int AddEnergy(int amount)
    {
        if (amount <= 0) return 0;
        var granted = Math.Min(amount, int.MaxValue - Energy);
        Energy += granted;
        return granted;
    }

    internal bool TryConsumeEnergy()
    {
        if (Energy <= 0) return false;
        Energy--;
        return true;
    }

    internal void MoveToWorld(int worldId)
    {
        if (worldId < 1) throw new ArgumentOutOfRangeException(nameof(worldId));
        CurrentWorldId = worldId;
        CurrentVillageLevel = 1;
    }

    internal void AddVillageProgress(int levels)
    {
        if (levels <= 0) return;
        CurrentVillageLevel = (int)Math.Min(int.MaxValue, (long)CurrentVillageLevel + levels);
    }
}
