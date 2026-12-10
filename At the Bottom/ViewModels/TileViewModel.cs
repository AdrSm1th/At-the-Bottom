using At_the_Bottom.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace At_the_Bottom.ViewModels
{
    public class TileViewModel : ObservableObject
    {
        private readonly Tile tile;

        public TileType Type => tile.Type;

        public double PixelLeft { get; }
        public double PixelTop { get; }
        public double Size { get; }

        public double FogOpacity =>
            !tile.IsExplored ? 1.0 :
            !tile.IsVisible ? 0.75 : 0.0;

        public TileViewModel(Tile tile, int tileSize)
        {
            this.tile = tile;

            PixelLeft = tile.Position.X * tileSize;
            PixelTop = tile.Position.Y * tileSize;
            Size = tileSize;
        }

        public void RefreshFog()
        {
            OnPropertyChanged(nameof(FogOpacity));
        }
    }
}