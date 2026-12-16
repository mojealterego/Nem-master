using NewMaster.Domain;

var tests = new (string Name, Action Run)[]
{
    ("triple match pays jackpot", () => {
        var result = SpinRules.Resolve(new[] { "Crown", "Crown", "Crown" }, 100);
        Equal(SpinOutcomeType.Jackpot, result.Type);
        Equal(1000L, result.Coins);
    }),
    ("jackpot uses five times base reward", () => Equal(2500L, SpinRules.Resolve(new[] { "Coin", "Coin", "Coin" }, 500).Coins)),
    ("jackpot saturates at Int64 max", () => Equal(long.MaxValue, SpinRules.Resolve(new[] { "A", "A", "A" }, long.MaxValue).Coins)),
    ("double coin grants minimum reward", () => Equal(250L, SpinRules.Resolve(new[] { "Coin", "Coin", "Chest" }, 100).Coins)),
    ("double coin grants base reward above minimum", () => Equal(500L, SpinRules.Resolve(new[] { "Coin", "Coin", "Chest" }, 500).Coins)),
    ("double energy grants configured energy", () => Equal(3, SpinRules.Resolve(new[] { "Energy", "Energy", "Chest" }, 100, 3).Energy)),
    ("double energy grants at least one", () => Equal(1, SpinRules.Resolve(new[] { "Energy", "Energy", "Chest" }, 100, 0).Energy)),
    ("double hammer grants village progress", () => Equal(1, SpinRules.Resolve(new[] { "Hammer", "Hammer", "Chest" }, 100).VillageProgress)),
    ("unmatched symbols grant nothing", () => Equal(SpinOutcomeType.Nothing, SpinRules.Resolve(new[] { "Coin", "Chest", "Hammer" }, 100).Type)),
    ("null slots rejected", () => Throws<ArgumentNullException>(() => SpinRules.Resolve(null!, 100))),
    ("wrong slot count rejected", () => Throws<ArgumentException>(() => SpinRules.Resolve(new[] { "Coin", "Coin" }, 100))),
    ("empty symbols rejected", () => Throws<ArgumentException>(() => SpinRules.Resolve(new[] { "Coin", "", "Coin" }, 100))),
    ("negative energy reward rejected", () => Throws<ArgumentOutOfRangeException>(() => SpinRules.Resolve(new[] { "Coin", "Coin", "Coin" }, 100, -1))),
    ("outcome copies supplied slots", () => {
        var slots = new[] { "Coin", "Coin", "Chest" };
        var result = SpinRules.Resolve(slots, 100);
        slots[0] = "Hacked";
        Equal("Coin", result.Slots[0]);
    }),
    ("spin resolution snapshots source symbols once", () => {
        var unstableSlots = new SwitchingReadOnlyList(
            new[] { "Coin", "Coin", "Chest" },
            new[] { "Crown", "Crown", "Crown" });
        var result = SpinRules.Resolve(unstableSlots, 100);
        Equal(SpinOutcomeType.Coins, result.Type);
        Equal("Coin", result.Slots[0]);
        Equal("Chest", result.Slots[2]);
    }),
    ("unknown spin outcome type is rejected", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, (SpinOutcomeType)999))),
    ("nothing outcome cannot carry a reward", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Nothing, coins: 1))),
    ("coin outcome cannot mix reward channels", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Coins, coins: 1, energy: 1))),
    ("energy outcome requires a positive energy reward", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Energy))),
    ("village outcome requires positive progress", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.VillageProgress))),
    ("coin outcome enforces minimum reward", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Coins, coins: 249))),
    ("jackpot outcome enforces minimum reward", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Jackpot, coins: 999))),
    ("negative coin outcome is rejected", () => Throws<ArgumentOutOfRangeException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Coins, coins: -1))),
    ("negative energy outcome is rejected", () => Throws<ArgumentOutOfRangeException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.Energy, energy: -1))),
    ("negative village progress outcome is rejected", () => Throws<ArgumentOutOfRangeException>(() => new SpinOutcome(new[] { "A", "B", "C" }, SpinOutcomeType.VillageProgress, villageProgress: -1))),
    ("null outcome slots are rejected", () => Throws<ArgumentNullException>(() => new SpinOutcome(null!, SpinOutcomeType.Nothing))),
    ("wrong outcome slot count is rejected", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", "B" }, SpinOutcomeType.Nothing))),
    ("blank outcome symbol is rejected", () => Throws<ArgumentException>(() => new SpinOutcome(new[] { "A", " ", "B" }, SpinOutcomeType.Nothing))),
    ("coin spending is atomic on insufficient balance", () => {
        var state = new PlayerGameState(coins: 99);
        False(new EconomyService().TrySpendCoins(state, 100));
        Equal(99L, state.Coins);
    }),
    ("zero coin spend is valid", () => True(new EconomyService().TrySpendCoins(new PlayerGameState(), 0))),
    ("negative coin spend is rejected", () => {
        var state = new PlayerGameState(coins: 10);
        False(new EconomyService().TrySpendCoins(state, -1));
        Equal(10L, state.Coins);
    }),
    ("coin grant saturates", () => {
        var state = new PlayerGameState(coins: long.MaxValue - 2);
        Equal(2L, new EconomyService().GrantCoins(state, 20));
        Equal(long.MaxValue, state.Coins);
    }),
    ("negative coin grant is ignored", () => Equal(0L, new EconomyService().GrantCoins(new PlayerGameState(), -5))),
    ("energy grant saturates", () => {
        var state = new PlayerGameState(energy: int.MaxValue - 1);
        Equal(1, new EconomyService().GrantEnergy(state, 10));
        Equal(int.MaxValue, state.Energy);
    }),
    ("negative energy grant is ignored", () => {
        var state = new PlayerGameState(energy: 4);
        Equal(0, new EconomyService().GrantEnergy(state, -1));
        Equal(4, state.Energy);
    }),
    ("energy consumption requires available energy", () => {
        var state = new PlayerGameState(energy: 1);
        var economy = new EconomyService();
        True(economy.TryConsumeEnergy(state));
        False(economy.TryConsumeEnergy(state));
        Equal(0, state.Energy);
    }),
    ("next world unlock consumes exact cost", () => {
        var state = new PlayerGameState(coins: 500, currentWorldId: 1, currentVillageLevel: 8);
        var catalog = new WorldCatalog(new[] {
            new WorldDefinition(1, "First", 0, 100),
            new WorldDefinition(2, "Second", 500, 200)
        });
        True(new ProgressionService().TryUnlockNextWorld(state, catalog));
        Equal(0L, state.Coins);
        Equal(2, state.CurrentWorldId);
        Equal(1, state.CurrentVillageLevel);
    }),
    ("next world unlock fails without funds and changes nothing", () => {
        var state = new PlayerGameState(coins: 499, currentWorldId: 1, currentVillageLevel: 8);
        var catalog = new WorldCatalog(new[] {
            new WorldDefinition(1, "First", 0, 100),
            new WorldDefinition(2, "Second", 500, 200)
        });
        False(new ProgressionService().TryUnlockNextWorld(state, catalog));
        Equal(499L, state.Coins);
        Equal(1, state.CurrentWorldId);
        Equal(8, state.CurrentVillageLevel);
    }),
    ("missing next world cannot unlock", () => {
        var state = new PlayerGameState(coins: 1000);
        False(new ProgressionService().TryUnlockNextWorld(state, new WorldCatalog(new[] {
            new WorldDefinition(1, "First", 0, 100)
        })));
        Equal(1000L, state.Coins);
    }),
    ("maximum world id does not overflow", () => {
        var state = new PlayerGameState(coins: 1000, currentWorldId: int.MaxValue);
        False(new ProgressionService().TryUnlockNextWorld(state, new WorldCatalog(Array.Empty<WorldDefinition>())));
        Equal(int.MaxValue, state.CurrentWorldId);
        Equal(1000L, state.Coins);
    }),
    ("duplicate world ids rejected", () => Throws<ArgumentException>(() => new WorldCatalog(new[] {
        new WorldDefinition(1, "First", 0, 100),
        new WorldDefinition(1, "Duplicate", 0, 100)
    }))),
    ("null world catalog source is rejected", () => Throws<ArgumentNullException>(() => new WorldCatalog(null!))),
    ("null world entry is rejected", () => Throws<ArgumentNullException>(() => new WorldCatalog(new WorldDefinition[] { null! }))),
    ("reward multiplier rounds deterministically", () => Equal(125L, new WorldDefinition(1, "World", 0, 100, rewardMultiplier: 1.25).GetScaledSpinReward())),
    ("reward multiplier saturates", () => Equal(long.MaxValue, new WorldDefinition(1, "World", 0, long.MaxValue, rewardMultiplier: 2).GetScaledSpinReward())),
    ("large integer reward remains exact above double precision", () => Equal(9_007_199_254_740_993L, new WorldDefinition(1, "World", 0, 9_007_199_254_740_993L).GetScaledSpinReward())),
    ("fractional reward uses midpoint to even", () => Equal(2L, new WorldDefinition(1, "World", 0, 2, rewardMultiplier: 1.25).GetScaledSpinReward())),
    ("extreme finite reward multiplier saturates", () => Equal(long.MaxValue, new WorldDefinition(1, "World", 0, 1, rewardMultiplier: double.MaxValue).GetScaledSpinReward())),
    ("zero base reward stays zero when reading raw scaled reward", () => Equal(0L, new WorldDefinition(1, "World", 0, 0).GetScaledSpinReward())),
    ("effective spin reward enforces gameplay floor for zero base reward", () => Equal(100L, new WorldDefinition(1, "World", 0, 0).GetEffectiveSpinReward())),
    ("effective spin reward enforces gameplay floor after multiplier scaling", () => Equal(100L, new WorldDefinition(1, "World", 0, 1, rewardMultiplier: 0.1).GetEffectiveSpinReward())),
    ("effective spin reward preserves scaled value above gameplay floor", () => Equal(125L, new WorldDefinition(1, "World", 0, 100, rewardMultiplier: 1.25).GetEffectiveSpinReward())),
    ("minimum world reward multiplier is enforced", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(1, "World", 0, 100, rewardMultiplier: 0.09))),
    ("NaN world multiplier is rejected", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(1, "World", 0, 100, rewardMultiplier: double.NaN))),
    ("infinite world multiplier is rejected", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(1, "World", 0, 100, rewardMultiplier: double.PositiveInfinity))),
    ("negative world unlock cost is rejected", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(1, "World", -1, 100))),
    ("negative world reward is rejected", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(1, "World", 0, -1))),
    ("negative world energy reward is rejected", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(1, "World", 0, 100, energyReward: -1))),
    ("blank world name is rejected", () => Throws<ArgumentException>(() => new WorldDefinition(1, " ", 0, 100))),
    ("invalid world id is rejected", () => Throws<ArgumentOutOfRangeException>(() => new WorldDefinition(0, "World", 0, 100))),
    ("invalid player starting state is rejected", () => Throws<ArgumentOutOfRangeException>(() => new PlayerGameState(coins: -1))),
    ("negative starting energy is rejected", () => Throws<ArgumentOutOfRangeException>(() => new PlayerGameState(energy: -1))),
    ("invalid starting world is rejected", () => Throws<ArgumentOutOfRangeException>(() => new PlayerGameState(currentWorldId: 0))),
    ("invalid starting village is rejected", () => Throws<ArgumentOutOfRangeException>(() => new PlayerGameState(currentVillageLevel: 0))),
    ("world catalog returns null for unknown world", () => Equal<WorldDefinition?>(null, new WorldCatalog(Array.Empty<WorldDefinition>()).Find(1))),
    ("null state is rejected by economy", () => Throws<ArgumentNullException>(() => new EconomyService().GrantCoins(null!, 1))),
    ("null state is rejected by progression", () => Throws<ArgumentNullException>(() => new ProgressionService().TryUnlockNextWorld(null!, new WorldCatalog(Array.Empty<WorldDefinition>())))),
    ("negative base spin reward is safely clamped", () => Equal(250L, SpinRules.Resolve(new[] { "Coin", "Coin", "Chest" }, -50).Coins)),
    ("spin service consumes energy and grants coin reward", () => {
        var state = new PlayerGameState(coins: 10, energy: 2);
        True(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, 500, 1, out var outcome));
        Equal(SpinOutcomeType.Coins, outcome!.Type);
        Equal(510L, state.Coins);
        Equal(1, state.Energy);
    }),
    ("spin service applies jackpot reward", () => {
        var state = new PlayerGameState(energy: 2);
        True(new SpinService().TryExecuteSpin(state, new[] { "Crown", "Crown", "Crown" }, 500, 1, out var outcome));
        Equal(SpinOutcomeType.Jackpot, outcome!.Type);
        Equal(2500L, state.Coins);
        Equal(1, state.Energy);
    }),
    ("spin service applies energy reward after consuming spin energy", () => {
        var state = new PlayerGameState(energy: 2);
        True(new SpinService().TryExecuteSpin(state, new[] { "Energy", "Energy", "Chest" }, 100, 3, out var outcome));
        Equal(SpinOutcomeType.Energy, outcome!.Type);
        Equal(4, state.Energy);
    }),
    ("spin service applies village progress", () => {
        var state = new PlayerGameState(energy: 2, currentVillageLevel: 4);
        True(new SpinService().TryExecuteSpin(state, new[] { "Hammer", "Hammer", "Chest" }, 100, 1, out var outcome));
        Equal(SpinOutcomeType.VillageProgress, outcome!.Type);
        Equal(5, state.CurrentVillageLevel);
        Equal(1, state.Energy);
    }),
    ("spin service consumes energy when no reward is resolved", () => {
        var state = new PlayerGameState(coins: 50, energy: 2, currentVillageLevel: 4);
        True(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Chest", "Hammer" }, 100, 1, out var outcome));
        Equal(SpinOutcomeType.Nothing, outcome!.Type);
        Equal(50L, state.Coins);
        Equal(1, state.Energy);
        Equal(4, state.CurrentVillageLevel);
    }),
    ("spin service leaves state unchanged when energy is unavailable", () => {
        var state = new PlayerGameState(coins: 50, energy: 0, currentVillageLevel: 4);
        False(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, 500, 1, out var outcome));
        Equal<SpinOutcome?>(null, outcome);
        Equal(50L, state.Coins);
        Equal(0, state.Energy);
        Equal(4, state.CurrentVillageLevel);
    }),
    ("spin service validates symbols before consuming energy", () => {
        var state = new PlayerGameState(energy: 2);
        Throws<ArgumentException>(() => new SpinService().TryExecuteSpin(state, new[] { "Coin" }, 500, 1, out _));
        Equal(2, state.Energy);
    }),
    ("spin service validates energy reward before consuming energy", () => {
        var state = new PlayerGameState(energy: 2);
        Throws<ArgumentOutOfRangeException>(() => new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, 500, -1, out _));
        Equal(2, state.Energy);
    }),
    ("spin service saturates coin grant without overflow", () => {
        var state = new PlayerGameState(coins: long.MaxValue - 10, energy: 2);
        True(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, 500, 1, out _));
        Equal(long.MaxValue, state.Coins);
        Equal(1, state.Energy);
    }),
    ("spin service saturates energy grant without overflow", () => {
        var state = new PlayerGameState(energy: int.MaxValue);
        True(new SpinService().TryExecuteSpin(state, new[] { "Energy", "Energy", "Chest" }, 100, int.MaxValue, out _));
        Equal(int.MaxValue, state.Energy);
    }),
    ("spin service saturates village progress without overflow", () => {
        var state = new PlayerGameState(energy: 2, currentVillageLevel: int.MaxValue);
        True(new SpinService().TryExecuteSpin(state, new[] { "Hammer", "Hammer", "Chest" }, 100, 1, out _));
        Equal(int.MaxValue, state.CurrentVillageLevel);
        Equal(1, state.Energy);
    }),
    ("spin service uses authoritative world energy reward configuration", () => {
        var state = new PlayerGameState(energy: 1);
        var world = new WorldDefinition(1, "World", 0, 100, energyReward: 3);
        True(new SpinService().TryExecuteSpin(state, new[] { "Energy", "Energy", "Chest" }, world, out var outcome));
        Equal(SpinOutcomeType.Energy, outcome!.Type);
        Equal(3, state.Energy);
    }),
    ("spin service selects the authoritative world for the player's current world", () => {
        var state = new PlayerGameState(energy: 1, currentWorldId: 2);
        var catalog = new WorldCatalog(new[] {
            new WorldDefinition(1, "First", 0, 100),
            new WorldDefinition(2, "Second", 0, 800, energyReward: 2, rewardMultiplier: 2)
        });
        True(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, catalog, out var outcome));
        Equal(SpinOutcomeType.Coins, outcome!.Type);
        Equal(1600L, outcome.Coins);
        Equal(1, state.Energy);
    }),
    ("spin service does not consume energy when the current world is missing", () => {
        var state = new PlayerGameState(coins: 25, energy: 2, currentWorldId: 3);
        var catalog = new WorldCatalog(new[] {
            new WorldDefinition(1, "First", 0, 100),
            new WorldDefinition(2, "Second", 0, 200)
        });
        False(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, catalog, out var outcome));
        Equal<SpinOutcome?>(null, outcome);
        Equal(25L, state.Coins);
        Equal(2, state.Energy);
    }),
    ("spin service rejects null catalog before consuming energy", () => {
        var state = new PlayerGameState(energy: 2);
        Throws<ArgumentNullException>(() => new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, null!, out _));
        Equal(2, state.Energy);
    }),
    ("spin service resolves authoritative world reward configuration", () => {
        var state = new PlayerGameState(energy: 2);
        var world = new WorldDefinition(1, "World", 0, 500, energyReward: 2, rewardMultiplier: 1.5);
        True(new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, world, out var outcome));
        Equal(SpinOutcomeType.Coins, outcome!.Type);
        Equal(750L, outcome.Coins);
        Equal(1, state.Energy);
    }),
    ("spin service rejects null world before consuming energy", () => {
        var state = new PlayerGameState(energy: 2);
        Throws<ArgumentNullException>(() => new SpinService().TryExecuteSpin(state, new[] { "Coin", "Coin", "Chest" }, null!, out _));
        Equal(2, state.Energy);
    }),
    ("spin service rejects null state before resolving input", () => Throws<ArgumentNullException>(() =>
        new SpinService().TryExecuteSpin(null!, new[] { "Coin", "Coin", "Chest" }, 500, 1, out _)))
};

var failures = new List<string>();
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception exception)
    {
        failures.Add($"FAIL {test.Name}: {exception.Message}");
        Console.WriteLine(failures[^1]);
    }
}

Console.WriteLine($"RESULT {tests.Length - failures.Count}/{tests.Length} passed");
return failures.Count == 0 ? 0 : 1;

static void True(bool condition)
{
    if (!condition) throw new InvalidOperationException("Expected true.");
}

static void False(bool condition)
{
    if (condition) throw new InvalidOperationException("Expected false.");
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected <{expected}> but received <{actual}>.");
}

static void Throws<TException>(Action action) where TException : Exception
{
    try { action(); }
    catch (TException) { return; }
    throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
}

sealed class SwitchingReadOnlyList : IReadOnlyList<string>
{
    private readonly string[] _enumeratedSymbols;
    private readonly string[] _indexedSymbols;

    public SwitchingReadOnlyList(string[] enumeratedSymbols, string[] indexedSymbols)
    {
        if (enumeratedSymbols.Length != indexedSymbols.Length)
            throw new ArgumentException("The symbol arrays must have equal lengths.");
        _enumeratedSymbols = (string[])enumeratedSymbols.Clone();
        _indexedSymbols = (string[])indexedSymbols.Clone();
    }

    public int Count => _enumeratedSymbols.Length;
    public string this[int index] => _indexedSymbols[index];

    public IEnumerator<string> GetEnumerator() =>
        ((IEnumerable<string>)_enumeratedSymbols).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() =>
        GetEnumerator();
}
