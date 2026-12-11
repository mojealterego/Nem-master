namespace NewMaster.Domain;

public sealed class WorldCatalog
{
    private readonly IReadOnlyDictionary<int, WorldDefinition> _worlds;

    public WorldCatalog(IEnumerable<WorldDefinition> worlds)
    {
        ArgumentNullException.ThrowIfNull(worlds);
        var map = new Dictionary<int, WorldDefinition>();
        foreach (var world in worlds)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (!map.TryAdd(world.Id, world))
                throw new ArgumentException($"Duplicate world id: {world.Id}.", nameof(worlds));
        }

        _worlds = map;
    }

    public WorldDefinition? Find(int worldId) =>
        _worlds.TryGetValue(worldId, out var world) ? world : null;
}
