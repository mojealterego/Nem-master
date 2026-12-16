namespace NewMaster.Domain;

public sealed class SpinService
{
    private readonly EconomyService _economy;

    public SpinService(EconomyService? economy = null)
    {
        _economy = economy ?? new EconomyService();
    }

    public bool TryExecuteSpin(
        PlayerGameState state,
        IReadOnlyList<string> slots,
        WorldCatalog catalog,
        out SpinOutcome? outcome)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(catalog);
        outcome = null;

        var world = catalog.Find(state.CurrentWorldId);
        if (world is null)
            return false;

        return TryExecuteSpin(state, slots, world, out outcome);
    }

    public bool TryExecuteSpin(
        PlayerGameState state,
        IReadOnlyList<string> slots,
        WorldDefinition world,
        out SpinOutcome? outcome)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(world);
        outcome = null;

        return TryExecuteSpin(
            state,
            slots,
            world.GetEffectiveSpinReward(),
            world.EnergyReward,
            out outcome);
    }

    public bool TryExecuteSpin(
        PlayerGameState state,
        IReadOnlyList<string> slots,
        long baseReward,
        int energyReward,
        out SpinOutcome? outcome)
    {
        ArgumentNullException.ThrowIfNull(state);
        outcome = null;

        // Resolve and validate all inputs before mutating player state.
        var resolved = SpinRules.Resolve(slots, baseReward, energyReward);

        if (!_economy.TryConsumeEnergy(state))
            return false;

        switch (resolved.Type)
        {
            case SpinOutcomeType.Coins:
            case SpinOutcomeType.Jackpot:
                _economy.GrantCoins(state, resolved.Coins);
                break;

            case SpinOutcomeType.Energy:
                _economy.GrantEnergy(state, resolved.Energy);
                break;

            case SpinOutcomeType.VillageProgress:
                state.AddVillageProgress(resolved.VillageProgress);
                break;

            case SpinOutcomeType.Nothing:
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(resolved), resolved.Type, "Unsupported spin outcome type.");
        }

        outcome = resolved;
        return true;
    }
}
