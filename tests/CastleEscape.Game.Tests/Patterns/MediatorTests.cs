using System.Reflection;
using CastleEscape.Contracts;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Events;
using CastleEscape.Game.Generation;
using CastleEscape.Game.PatternDemos;
using CastleEscape.Game.Sessions;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Tests.Patterns
{
    public class MediatorTests
    {
        private static readonly string[] LeverRoom =
        [
            "#########",
            "#1L...L2#",
            "#.......#",
            "####D####",
            "###.EE.##",
            "#########",
        ];

        private static readonly GridPos LeftLever = new GridPos(2, 1);
        private static readonly GridPos RightLever = new GridPos(6, 1);
        private static readonly GridPos Floor = new GridPos(3, 2);
        private static readonly GridPos LeftExit = new GridPos(4, 4);
        private static readonly GridPos RightExit = new GridPos(5, 4);

        [Fact]
        public void BothLevers_OpenTheDoor_ThroughTheMediator()
        {
            var level = BuildLevel();
            var events = new List<GameEvent>();
            var mediator = Wire(level, DoorMode.Latch, events);
            var ana = PlayerAt("Ana", LeftLever);
            var ben = PlayerAt("Ben", Floor);

            mediator.UpdateLevers([ana, ben]);
            Assert.False(level.Door!.IsOpen);

            ben.TeleportTo(RightLever);
            mediator.UpdateLevers([ana, ben]);

            Assert.True(level.Door.IsOpen);
            Assert.Equal(2, events.OfType<LeverChanged>().Count());
            Assert.Single(events.OfType<DoorOpened>());
        }

        [Fact]
        public void LeversWithoutAMediator_NeverTouchTheDoor()
        {
            var level = BuildLevel();
            var players = new List<PlayerEntity> { PlayerAt("Ana", LeftLever), PlayerAt("Ben", RightLever) };

            foreach (var lever in level.Levers)
            {
                lever.CheckPlayers(players);
            }

            Assert.All(level.Levers, lever => Assert.True(lever.IsActive));
            Assert.False(level.Door!.IsOpen);
        }

        [Theory]
        [InlineData(DoorMode.Latch, true)]
        [InlineData(DoorMode.HoldWhileActive, false)]
        public void ReleasingALever_KeepsTheDoorOpenOnlyInLatchMode(DoorMode mode, bool staysOpen)
        {
            var level = BuildLevel();
            var events = new List<GameEvent>();
            var mediator = Wire(level, mode, events);
            var ana = PlayerAt("Ana", LeftLever);
            var ben = PlayerAt("Ben", RightLever);
            mediator.UpdateLevers([ana, ben]);
            Assert.True(level.Door!.IsOpen);

            ana.TeleportTo(Floor);
            mediator.UpdateLevers([ana, ben]);

            Assert.Equal(staysOpen, level.Door.IsOpen);
            Assert.Equal(staysOpen ? 0 : 1, events.OfType<DoorClosed>().Count());
        }

        [Fact]
        public void LevelCompletes_OnlyWhenBothPlayersStandOnTheExit()
        {
            var level = BuildLevel();
            var events = new List<GameEvent>();
            var mediator = Wire(level, DoorMode.Latch, events);
            var ana = PlayerAt("Ana", LeftExit);
            var ben = PlayerAt("Ben", Floor);

            Assert.False(mediator.UpdateExit([ana, ben]));

            ben.TeleportTo(RightExit);

            Assert.True(mediator.UpdateExit([ana, ben]));
            Assert.Equal(2, events.OfType<PlayerReachedExit>().Count());
        }

        [Fact]
        public void LeavingTheExit_UndoesCompletion()
        {
            var level = BuildLevel();
            var mediator = Wire(level, DoorMode.Latch, new List<GameEvent>());
            var ana = PlayerAt("Ana", LeftExit);
            var ben = PlayerAt("Ben", RightExit);
            Assert.True(mediator.UpdateExit([ana, ben]));

            ana.TeleportTo(Floor);

            Assert.False(mediator.UpdateExit([ana, ben]));
        }

        [Theory]
        [InlineData(CloneMode.Deep)]
        [InlineData(CloneMode.Shallow)]
        public void RestartedLevel_IsWiredToItsOwnMediator(CloneMode mode)
        {
            var level = BuildLevel();
            var (world, ana, ben) = World(level, mode);
            var firstMediator = world.Exit;

            world.RestartFromCheckpoint();
            ana.TeleportTo(LeftLever);
            ben.TeleportTo(RightLever);
            world.Exit!.UpdateLevers(world.Players);

            Assert.NotSame(firstMediator, world.Exit);
            Assert.True(world.Level!.Door!.IsOpen);
        }

        [Fact]
        public void RestoredMemento_IsWiredToItsOwnMediator()
        {
            var level = BuildLevel();
            var (world, ana, ben) = World(level, CloneMode.Deep);
            var saved = world.Save();
            ana.TeleportTo(LeftExit);
            world.Exit!.UpdateExit(world.Players);

            world.Restore(saved);
            ana.TeleportTo(LeftLever);
            ben.TeleportTo(RightLever);
            world.Exit!.UpdateLevers(world.Players);

            Assert.True(world.Level!.Door!.IsOpen);
            Assert.Single(world.Events.OfType<DoorOpened>());
        }

        [Theory]
        [InlineData(typeof(Lever))]
        [InlineData(typeof(ExitDoor))]
        [InlineData(typeof(ExitZone))]
        public void Colleagues_HoldNoReferenceToEachOther(Type colleague)
        {
            Type[] others = [typeof(Lever), typeof(ExitDoor), typeof(ExitZone), typeof(ExitMediator)];

            var fieldTypes = InstanceFieldTypes(colleague);

            Assert.DoesNotContain(fieldTypes, type => others.Any(other => type == other || type.GenericTypeArguments.Contains(other)));
        }

        [Fact]
        public void Lever_AndExitZone_KnowOnlyTheMediatorInterface()
        {
            Assert.Contains(typeof(IExitMediator), InstanceFieldTypes(typeof(Lever)));
            Assert.Contains(typeof(IExitMediator), InstanceFieldTypes(typeof(ExitZone)));
        }

        [Fact]
        public void Demo_OpensTheDoorAndCompletesTheLevel()
        {
            var response = new MediatorDemo().Run(DemoOptions.None);

            Assert.Equal(true, response.Evidence["doorOpen"]);
            Assert.Equal(true, response.Evidence["levelComplete"]);
            Assert.Contains(response.Trace, line => line.Contains("lever-1 -> mediator: LeverChanged"));
        }

        private static LevelState BuildLevel()
        {
            return new RowsLevelProvider(DemoWorld.Catalog, LeverRoom).CreateLevel(1, seed: 0);
        }

        private static ExitMediator Wire(LevelState level, DoorMode mode, List<GameEvent> events)
        {
            return new ExitMediator(level.Levers, level.Door, new ExitZone(level.ExitTiles), mode, events);
        }

        private static PlayerEntity PlayerAt(string name, GridPos tile)
        {
            return new PlayerEntity(Guid.NewGuid(), name, DemoWorld.Catalog.GetCharacter("scout"), tile);
        }

        private static (GameWorld World, PlayerEntity Ana, PlayerEntity Ben) World(LevelState level, CloneMode mode)
        {
            var (p1, p2) = DemoWorld.TwoPlayers(level);
            var patterns = new PatternOptions { PrototypeCloneMode = mode };
            var world = new GameWorld([p1, p2], new GameOptions(), patterns);
            world.BeginLevel(level);
            return (world, p1.Entity!, p2.Entity!);
        }

        private static List<Type> InstanceFieldTypes(Type type)
        {
            var types = new List<Type>();
            for (var current = type; current != null; current = current.BaseType)
            {
                foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    types.Add(field.FieldType);
                }
            }
            return types;
        }
    }
}
