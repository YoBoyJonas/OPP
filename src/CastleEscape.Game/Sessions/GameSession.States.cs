using CastleEscape.Contracts;
using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.Sessions;

public partial class GameSession
{
    [DesignPattern("State", "State")]
    private interface ISessionState
    {
        SessionPhase Phase { get; }
        bool CanJoin => false;
        bool CanSelectCharacter => false;
        bool CanPlay => false;
        bool IsFinished => false;
        void Tick(GameSession session, double seconds);
    }

    private abstract class IdleState : ISessionState
    {
        public abstract SessionPhase Phase { get; }
        public virtual bool CanJoin => false;
        public virtual bool CanSelectCharacter => false;
        public virtual bool IsFinished => false;
        public void Tick(GameSession session, double seconds) => session._commands.DiscardPending();
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class WaitingForPlayersState : IdleState
    {
        public static readonly WaitingForPlayersState Instance = new();
        public override SessionPhase Phase => SessionPhase.WaitingForPlayers;
        public override bool CanJoin => true;
        public override bool CanSelectCharacter => true;
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class CharacterSelectState : IdleState
    {
        public static readonly CharacterSelectState Instance = new();
        public override SessionPhase Phase => SessionPhase.CharacterSelect;
        public override bool CanSelectCharacter => true;
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class LoadingLevelState : ISessionState
    {
        public static readonly LoadingLevelState Instance = new();
        public SessionPhase Phase => SessionPhase.LoadingLevel;
        public void Tick(GameSession session, double seconds)
        {
            session._commands.DiscardPending();
            session.LoadLevel(session._levelIndex);
        }
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class PlayingState : ISessionState
    {
        public static readonly PlayingState Instance = new();
        public SessionPhase Phase => SessionPhase.Playing;
        public bool CanPlay => true;
        public void Tick(GameSession session, double seconds) => session.TickPlaying(seconds);
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class LevelCompleteState : ISessionState
    {
        public static readonly LevelCompleteState Instance = new();
        public SessionPhase Phase => SessionPhase.LevelComplete;
        public void Tick(GameSession session, double seconds)
        {
            session._commands.DiscardPending();
            session._transitionLeft -= seconds;
            if (session._transitionLeft <= 0) session.AdvanceLevel();
        }
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class VictoryState : IdleState
    {
        public static readonly VictoryState Instance = new();
        public override SessionPhase Phase => SessionPhase.Victory;
        public override bool IsFinished => true;
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class DefeatState : IdleState
    {
        public static readonly DefeatState Instance = new();
        public override SessionPhase Phase => SessionPhase.Defeat;
        public override bool IsFinished => true;
    }

    [DesignPattern("State", "ConcreteState")]
    private sealed class AbortedState : IdleState
    {
        public static readonly AbortedState Instance = new();
        public override SessionPhase Phase => SessionPhase.Aborted;
        public override bool IsFinished => true;
    }

    // Only maps the public wire enum to an object; behaviour is polymorphic.
    private static ISessionState StateFor(SessionPhase phase) => phase switch
    {
        SessionPhase.WaitingForPlayers => WaitingForPlayersState.Instance,
        SessionPhase.CharacterSelect => CharacterSelectState.Instance,
        SessionPhase.LoadingLevel => LoadingLevelState.Instance,
        SessionPhase.Playing => PlayingState.Instance,
        SessionPhase.LevelComplete => LevelCompleteState.Instance,
        SessionPhase.Victory => VictoryState.Instance,
        SessionPhase.Defeat => DefeatState.Instance,
        SessionPhase.Aborted => AbortedState.Instance,
        _ => throw new ArgumentOutOfRangeException(nameof(phase))
    };
}
