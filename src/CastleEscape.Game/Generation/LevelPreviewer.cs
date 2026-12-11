using CastleEscape.Contracts;
using CastleEscape.Contracts.Content;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.Sessions;
using CastleEscape.Game.World;
using CastleEscape.Game.World.Regions;

namespace CastleEscape.Game.Generation;

/// <summary>Builds levels outside a session for the preview endpoint.</summary>
public sealed class LevelPreviewer(ContentCatalog catalog, GameOptions game, GenerationOptions generation)
{
    private readonly LevelProvider _levels = new(catalog, game, generation);

    public LevelPreviewResponse Preview(int index, int seed, string? preset = null)
    {
        var definition = catalog.Data.Levels.FirstOrDefault(l => l.Index == index)
            ?? throw new GameException(GameErrorCode.InvalidRequest, $"There is no level {index}; levels are 1-{catalog.Data.Levels.Count}.");

        string builder;
        LevelState level;
        if (string.IsNullOrWhiteSpace(preset))
        {
            builder = nameof(ProceduralLevelBuilder);
            try
            {
                level = _levels.Generate(definition, seed);
            }
            catch (LevelGenerationException ex)
            {
                throw new GameException(GameErrorCode.LevelGenerationFailed, ex.Message);
            }
        }
        else
        {
            builder = nameof(PresetLevelBuilder);
            try
            {
                level = _levels.BuildPreset(definition, preset, seed);
            }
            catch (LevelBuildException ex)
            {
                throw new GameException(GameErrorCode.InvalidRequest, ex.Message);
            }
        }

        var errors = LevelValidator.Validate(level, generation.MinZombieDistanceFromStart);
        var layout = SnapshotMapper.ToLayout(Guid.Empty, level);
        var statistics = new LevelStatisticsVisitor();
        level.Accept(statistics);
        return new LevelPreviewResponse(index, level.Theme, builder, seed, level.Seed, level.Grid.Width, level.Grid.Height,
            layout.Rows, layout.Obstacles,
            level.Zombies.Select(z => new PreviewZombieDto(z.Id, z.Definition.Id, z.GetType().Name, z.Strategy.Kind, z.Tile.X, z.Tile.Y)).ToArray(),
            errors.Count == 0, errors.ToArray(), ToDto(LevelRegions.Build(level)),
            ToDto(statistics));
    }

    private static PreviewRegionDto ToDto(IMapArea area)
    {
        var children = new List<PreviewRegionDto>();
        if (area is MapRegion region)
        {
            foreach (var child in region.Children)
            {
                children.Add(ToDto(child));
            }
        }
        return new PreviewRegionDto(area.Name, area.TileCount(), children.ToArray());
    }

    private static PreviewStatisticsDto ToDto(LevelStatisticsVisitor statistics)
    {
        return new PreviewStatisticsDto(statistics.HealthItems, statistics.RewardItems, statistics.PowerItems,
            statistics.Levers, statistics.Zombies, statistics.AvailableScore, statistics.AvailableHealth);
    }

    public IReadOnlyList<string> Presets() => PresetMaps.Available();
}
