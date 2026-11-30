namespace CastleEscape;

// STRATEGY: how a zombie picks its next step towards the nearest player
public interface IZombieMovementStrategy
{
    Direction NextStep(Zombie zombie, GameWorld world);
}

public abstract class ChaseStrategy : IZombieMovementStrategy
{
    public Direction NextStep(Zombie zombie, GameWorld world)
    {
        var target = world.Players.OrderBy(p => p.Position.DistanceTo(zombie.Position)).FirstOrDefault();
        if (target == null) return Direction.None;

        var goal = Goal(zombie, target, world);
        return goal == zombie.Position ? Direction.None : StepTowards(zombie, goal, world);
    }

    protected virtual GridPos Goal(Zombie zombie, Player target, GameWorld world) => target.Position;

    protected abstract Direction StepTowards(Zombie zombie, GridPos goal, GameWorld world);

    // walks back from the goal to find the first step of the path
    protected static Direction FirstStep(Dictionary<GridPos, GridPos> cameFrom, GridPos from, GridPos goal)
    {
        if (!cameFrom.ContainsKey(goal)) return Direction.None;
        var step = goal;
        while (cameFrom[step] != from) step = cameFrom[step];
        return GridPos.Directions.First(d => from.Move(d) == step);
    }
}

// a neighbour tile that is closer to the goal, can get stuck behind walls
public class GreedyChaseStrategy : ChaseStrategy
{
    protected override Direction StepTowards(Zombie zombie, GridPos goal, GameWorld world)
    {
        foreach (var direction in GridPos.Directions)
        {
            var next = zombie.Position.Move(direction);
            if (next.DistanceTo(goal) < zombie.Position.DistanceTo(goal) && zombie.CanEnter(next, world)) return direction;
        }
        return Direction.None;
    }
}

// shortest path, searches in every direction
public class BfsChaseStrategy : ChaseStrategy
{
    protected override Direction StepTowards(Zombie zombie, GridPos goal, GameWorld world)
    {
        var cameFrom = new Dictionary<GridPos, GridPos> { [zombie.Position] = null };
        var queue = new Queue<GridPos>();
        queue.Enqueue(zombie.Position);

        while (queue.Count > 0 && !cameFrom.ContainsKey(goal))
        {
            var current = queue.Dequeue();
            foreach (var direction in GridPos.Directions)
            {
                var next = current.Move(direction);
                if (cameFrom.ContainsKey(next) || (next != goal && !zombie.CanEnter(next, world))) continue;
                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }
        return FirstStep(cameFrom, zombie.Position, goal);
    }
}

// shortest path, searches towards the goal first
public class AStarChaseStrategy : ChaseStrategy
{
    protected override Direction StepTowards(Zombie zombie, GridPos goal, GameWorld world)
    {
        var cameFrom = new Dictionary<GridPos, GridPos> { [zombie.Position] = null };
        var cost = new Dictionary<GridPos, int> { [zombie.Position] = 0 };
        var open = new PriorityQueue<GridPos, int>();
        open.Enqueue(zombie.Position, 0);

        while (open.Count > 0)
        {
            var current = open.Dequeue();
            if (current == goal) break;
            foreach (var direction in GridPos.Directions)
            {
                var next = current.Move(direction);
                if (next != goal && !zombie.CanEnter(next, world)) continue;

                int nextCost = cost[current] + 1;
                if (cost.ContainsKey(next) && cost[next] <= nextCost) continue;
                cost[next] = nextCost;
                cameFrom[next] = current;
                open.Enqueue(next, nextCost + next.DistanceTo(goal));
            }
        }
        return FirstStep(cameFrom, zombie.Position, goal);
    }
}

// A* to where the player is going, up to 3 tiles ahead
public class PredictiveChaseStrategy : AStarChaseStrategy
{
    protected override GridPos Goal(Zombie zombie, Player target, GameWorld world)
    {
        var goal = target.Position;
        if (target.Held == Direction.None) return goal;

        for (int i = 0; i < 3 && zombie.CanEnter(goal.Move(target.Held), world); i++)
            goal = goal.Move(target.Held);
        return goal == zombie.Position ? target.Position : goal;
    }
}

public static class ZombieStrategies
{
    public static IZombieMovementStrategy Create(string name)
    {
        if (name == "Greedy") return new GreedyChaseStrategy();
        if (name == "Bfs") return new BfsChaseStrategy();
        if (name == "AStar") return new AStarChaseStrategy();
        if (name == "Predictive") return new PredictiveChaseStrategy();
        throw new InvalidOperationException("No strategy " + name);
    }
}
