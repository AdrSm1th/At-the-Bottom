
using At_the_Bottom.Models;
using ReactiveUI;

namespace At_the_Bottom.ViewModels
{
    public class TileViewModel : ReactiveObject
    {
        private readonly Tile tile;

        public TileType Type => tile.Type;

        public double PixelLeft { get; }
        public double PixelTop { get; }
        public double Size { get; }

        private readonly ObservableAsPropertyHelper<double>
            fogOpacity;

        public double FogOpacity => fogOpacity.Value;

        public TileViewModel(Tile tile, int tileSize)
        {
            this.tile = tile;

            PixelLeft = tile.Position.X * tileSize;
            PixelTop = tile.Position.Y * tileSize;
            Size = tileSize;

            fogOpacity = tile.WhenAnyValue(
                t => t.IsExplored,
                t => t.IsVisible,
                (explored, visible) =>
                    !explored ? 1.0 :
                    !visible ? 0.75 : 0.0
            )
            .ToProperty(
                this,
                x => x.FogOpacity,
                initialValue: 1.0
            );
        }

        public string? SpritePath => Type switch
        {
            TileType.Floor =>
                "pack://application:,,,/Assets/Sprites/floor_grey.png",

            TileType.Wall =>
                "pack://application:,,,/Assets/Sprites/wall.png",

            TileType.Stairs =>
                "pack://application:,,,/Assets/Sprites/stairs.png",

            _ => null
        };
    }
}
