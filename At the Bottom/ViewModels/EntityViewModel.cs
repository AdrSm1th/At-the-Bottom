using At_the_Bottom.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace At_the_Bottom.ViewModels
{
    public class EntityViewModel(Entity entity, int tileSize) : ObservableObject
    {
        public double PixelLeft => entity.Position.X * Size;
        public double PixelTop => entity.Position.Y * Size;
        public char Symbol => entity.Symbol;
        public int Size { get; } = tileSize;
        public Entity Model { get; } = entity;
        public bool IsPlayer => Model is Player;

        private bool isVisible = true;

        public bool IsVisible
        {
            get => isVisible;
            private set => SetProperty(ref isVisible, value);
        }

        public string? SpritePath => Model switch
        {
            Player => "pack://application:,,,/Assets/Sprites/kael_front.png",

            Monster { Symbol: 's' } =>
                "pack://application:,,,/Assets/Sprites/skeleton.png",

            Monster { Symbol: 'g' } =>
                "pack://application:,,,/Assets/Sprites/goblin.png",

            _ => null
        };

        public bool HasSprite => SpritePath != null;
        public void SetVisible(bool visible)
        {
            IsVisible = visible;
        }
        public void RefreshPosition()
        {
            OnPropertyChanged(nameof(PixelLeft));
            OnPropertyChanged(nameof(PixelTop));
        }
    }
}
