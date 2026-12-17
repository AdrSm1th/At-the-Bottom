
using ReactiveUI;

namespace At_the_Bottom.Models
{
    public class Tile(TileType type, Position position)
        : ReactiveObject
    {
        public TileType Type { get; set; } = type;

        private bool isVisible = false;

        public bool IsVisible
        {
            get => isVisible;
            set => this.RaiseAndSetIfChanged(
                ref isVisible, value);
        }

        private bool isExplored = false;

        public bool IsExplored
        {
            get => isExplored;
            set => this.RaiseAndSetIfChanged(
                ref isExplored, value);
        }

        public Position Position { get; set; } = position;

        public bool IsWalkable => Type != TileType.Wall;

        public bool IsEnemy { get; set; } = false;
    }
}
