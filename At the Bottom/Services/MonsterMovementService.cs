
using At_the_Bottom.Models;

namespace At_the_Bottom.Services
{
    public class MonsterMovementService
    {
        private static readonly (int dx, int dy)[] directions =
        [
            (1, 0),
            (-1, 0),
            (0, 1),
            (0, -1)
        ];

        public Position? FindNextStep(
            Level level,
            Position start,
            Position target,
            Func<int, int, bool> isOccupied)
        {
            Queue<Position> queue = new();

            Dictionary<Position, Position?> parents = new();

            queue.Enqueue(start);
            parents[start] = null;

            while (queue.Count > 0)
            {
                Position current = queue.Dequeue();

                if (current.Equals(target))
                    break;

                foreach (var (dx, dy) in directions)
                {
                    int x = current.X + dx;
                    int y = current.Y + dy;

                    Position next = new Position(x, y);

                    if (!level.IsWalkedble(x, y))
                        continue;

                    if (level.GetTile(x, y)?.Type == TileType.Stairs)
                        continue;

                    if (parents.ContainsKey(next))
                        continue;

                    if (!next.Equals(target) && isOccupied(x, y))
                        continue;

                    parents[next] = current;
                    queue.Enqueue(next);
                }
            }

            if (!parents.ContainsKey(target) || start.Equals(target))
                return null;

            Position step = target;

            while (parents[step] is Position previous &&
                   !previous.Equals(start))
            {
                step = previous;
            }

            return step;
        }
    }
}
