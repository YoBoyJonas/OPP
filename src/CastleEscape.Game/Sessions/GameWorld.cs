using CastleEscape.Contracts;
using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Events;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Sessions;

[DesignPattern("Memento", "Originator")]
public sealed class GameWorld(IReadOnlyList<PlayerSlot> slots, GameOptions options, PatternOptions patterns)
{
    private int _levelGeneration;

    /// <summary>A clone of <see cref="Pristine"/>.</summary>
    public LevelState? Level { get; private set; }

    /// <summary>The level as it was built (the prototype); never played on.</summary>
    public LevelState? Pristine { get; private set; }

    public ExitMediator? Exit { get; private set; }
    public LevelCheckpoint? Checkpoint { get; private set; }
    public double LevelElapsed { get; set; }
    public int LevelVersion { get; private set; }
    public List<GameEvent> Events { get; } = [];

    public IReadOnlyList<PlayerEntity> Players => slots.Where(s => s.Entity is not null).Select(s => s.Entity!).ToList();

    public PlayerEntity? FindPlayer(Guid playerId) => slots.FirstOrDefault(s => s.PlayerId == playerId)?.Entity;

    public GameOptions Options => options;

    public void BeginLevel(LevelState built)
    {
        _levelGeneration++;
        Pristine = built;
        Checkpoint = new LevelCheckpoint(Players.ToDictionary(p => p.PlayerId, p => (p.Lives, p.Score)));
        StartOn(FreshCopy());
    }

    public LevelState FreshCopy() => Pristine!.Clone(patterns.PrototypeCloneMode);

    public void StartOn(LevelState level)
    {
        Replace(level, elapsed: 0);
        foreach (var slot in slots.Where(s => s.Entity is not null))
        {
            slot.Entity!.PlaceAt(level.StartTiles[slot.Slot - 1]);
            slot.Entity.Powers.Clear();
        }
    }

    public void Resume(LevelState level, double elapsed) => Replace(level, elapsed);

    [DesignPattern("Memento", "Memento")]
    public interface IMemento { }

    [DesignPattern("Memento", "ConcreteMemento")]
    private sealed class WorldMemento(GameWorld owner, int generation, LevelState level, double elapsed,
        PlayerSnapshot[] players, Guid[] playersOnExit) : IMemento
    {
        internal readonly GameWorld Owner = owner;
        internal readonly int Generation = generation;
        internal readonly LevelState Level = level;
        internal readonly double Elapsed = elapsed;
        internal readonly PlayerSnapshot[] Players = players;
        internal readonly Guid[] PlayersOnExit = playersOnExit;
        public override string ToString() => "GameWorld memento";
    }

    private sealed record PlayerSnapshot(Guid Id, int Lives, int Score, GridPos Start, GridPos Tile,
        GridPos? Next, double Progress, Direction Facing, Direction Held, Direction Tapped, long Sequence,
        ActivePower[] Powers, PowerCombo[] Combos);

    public IMemento Save()
    {
        if (Level is null) throw new InvalidOperationException("No level loaded.");
        return new WorldMemento(this, _levelGeneration, Level.DeepClone(), LevelElapsed,
            Players.Select(p => new PlayerSnapshot(p.PlayerId, p.Lives, p.Score, p.StartTile, p.Tile, p.NextTile,
                p.Progress, p.Facing, p.HeldDirection, p.TappedDirection, p.DirectionSequence,
                p.Powers.Active.Select(a => a.Copy()).ToArray(), p.Powers.Combos.ToArray())).ToArray(),
            Exit!.CapturePlayersOnExit());
    }

    public void Restore(IMemento memento)
    {
        if (memento is not WorldMemento saved || !ReferenceEquals(saved.Owner, this) || saved.Generation != _levelGeneration)
            throw new InvalidOperationException("Memento belongs to a different world or level generation.");
        Replace(saved.Level.DeepClone(), saved.Elapsed);
        foreach (var snapshot in saved.Players)
        {
            var player = FindPlayer(snapshot.Id)!;
            player.PlaceAt(snapshot.Start);
            player.RestoreStats(snapshot.Lives, snapshot.Score);
            player.RestoreMotion(snapshot.Tile, snapshot.Next, snapshot.Progress, snapshot.Facing);
            player.HeldDirection = snapshot.Held;
            player.TappedDirection = snapshot.Tapped;
            player.DirectionSequence = snapshot.Sequence;
            player.Powers.RestoreSnapshot(snapshot.Powers, snapshot.Combos);
        }
        Exit!.RestorePlayersOnExit(saved.PlayersOnExit);
    }

    public void RestartFromCheckpoint()
    {
        foreach (var player in Players)
        {
            var (lives, score) = Checkpoint!.Players[player.PlayerId];
            player.RestoreStats(lives, score);
        }
        StartOn(FreshCopy());
    }

    private void Replace(LevelState level, double elapsed)
    {
        Level = level;
        Exit = new ExitMediator(level.Levers, level.Door, new ExitZone(level.ExitTiles), options.DoorMode, Events);
        LevelElapsed = elapsed;
        LevelVersion++;
    }
}
