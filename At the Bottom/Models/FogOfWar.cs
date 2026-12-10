namespace At_the_Bottom.Models
{
    public class FogOfWar
    {
        private readonly Level level;
        private readonly int radius;

        public FogOfWar(Level level, int radius = 2)
        {
            this.level = level;
            this.radius = radius;
        }

        public void Update(Position playerPos)
        {
            // Сбрасываем текущую видимость
            for (int x = 0; x < level.Width; x++)
            {
                for (int y = 0; y < level.Height; y++)
                {
                    level.Tiles[x, y].IsVisible = false;
                }
            }

            // Проверяем клетки вокруг игрока
            for (int x = Math.Max(0, playerPos.X - radius);
                 x <= Math.Min(level.Width - 1, playerPos.X + radius);
                 x++)
            {
                for (int y = Math.Max(0, playerPos.Y - radius);
                     y <= Math.Min(level.Height - 1, playerPos.Y + radius);
                     y++)
                {
                    int dx = x - playerPos.X;
                    int dy = y - playerPos.Y;

                    // Проверяем расстояние
                    if (dx * dx + dy * dy > radius * radius)
                        continue;

                    // Проверяем, не мешают ли стены
                    if (!HasLineOfSight(
                        playerPos.X, playerPos.Y, x, y))
                        continue;

                    Tile tile = level.Tiles[x, y];

                    tile.IsVisible = true;
                    tile.IsExplored = true;
                }
            }
        }

        private bool HasLineOfSight(
            int x0, int y0,
            int x1, int y1)
        {
            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);

            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;

            int error = dx - dy;

            while (x0 != x1 || y0 != y1)
            {
                int e2 = 2 * error;

                int nextX = x0;
                int nextY = y0;

                if (e2 > -dy)
                {
                    error -= dy;
                    nextX += sx;
                }

                if (e2 < dx)
                {
                    error += dx;
                    nextY += sy;
                }

                // Не видим через угол из двух стен
                if (nextX != x0 && nextY != y0 &&
                    IsWall(nextX, y0) &&
                    IsWall(x0, nextY))
                {
                    return false;
                }

                x0 = nextX;
                y0 = nextY;

                // Саму целевую клетку видно,
                // даже если она является стеной
                if (x0 == x1 && y0 == y1)
                    return true;

                // Но дальше стены обзор не проходит
                if (IsWall(x0, y0))
                    return false;
            }

            return true;
        }

        private bool IsWall(int x, int y)
        {
            return level.GetTile(x, y)?.Type == TileType.Wall;
        }
    }
}