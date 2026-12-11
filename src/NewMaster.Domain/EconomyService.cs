namespace NewMaster.Domain;

public sealed class EconomyService
{
    public bool TrySpendCoins(PlayerGameState state, long amount)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.SpendCoins(amount);
    }

    public long GrantCoins(PlayerGameState state, long amount)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.AddCoins(amount);
    }

    public int GrantEnergy(PlayerGameState state, int amount)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.AddEnergy(amount);
    }

    public bool TryConsumeEnergy(PlayerGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.TryConsumeEnergy();
    }
}
