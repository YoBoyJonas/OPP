using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Sessions
{
    /// <summary>Counts what a level holds and adds up the score and lives its items can give.</summary>
    [DesignPattern("Visitor", "ConcreteVisitor")]
    internal sealed class LevelStatisticsVisitor : IEntityVisitor
    {
        public LevelStatisticsVisitor()
        {
        }

        public int HealthItems { get; private set; }

        public int RewardItems { get; private set; }

        public int PowerItems { get; private set; }

        public int Levers { get; private set; }

        public int Zombies { get; private set; }

        /// <summary>The score for collecting every reward item.</summary>
        public int AvailableScore { get; private set; }

        /// <summary>The lives all health items together can restore.</summary>
        public int AvailableHealth { get; private set; }

        public void Visit(ItemEntity item)
        {
            if (item.Kind == ConsumableKind.Health)
            {
                HealthItems++;
                AvailableHealth += item.Definition.HealthValue;
            }
            else if (item.Kind == ConsumableKind.Reward)
            {
                RewardItems++;
                AvailableScore += item.Definition.ScoreValue;
            }
            else
            {
                PowerItems++;
            }
        }

        public void Visit(Lever lever)
        {
            Levers++;
        }

        public void Visit(ZombieEntity zombie)
        {
            Zombies++;
        }
    }
}
