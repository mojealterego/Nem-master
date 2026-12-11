namespace NewMaster.Domain;

public sealed class ProgressionService
{
    private readonly EconomyService _economy;

    public ProgressionService(EconomyService? economy = null)
    {
        _economy = economy ?? new EconomyService();
    }

    public bool TryUnlockNextWorld(PlayerGameState state, WorldCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(catalog);

        if (state.CurrentWorldId == int.MaxValue)
            return false;

        var next = catalog.Find(state.CurrentWorldId + 1);
        if (next is null || !_economy.TrySpendCoins(state, next.UnlockCost))
            return false;

        state.MoveToWorld(next.Id);
        return true;
    }
}
