
using At_the_Bottom.Models;
using ReactiveUI;
using System.Reactive.Linq;

namespace At_the_Bottom.ViewModels
{
    public class EntityViewModel : ReactiveObject
    {
        public Entity Model { get; }
        public int Size { get; }
        public char Symbol => Model.Symbol;
        public bool IsPlayer => Model is Player;

        private readonly ObservableAsPropertyHelper<double>
            pixelLeft;

        public double PixelLeft => pixelLeft.Value;

        private readonly ObservableAsPropertyHelper<double>
            pixelTop;

        public double PixelTop => pixelTop.Value;

        private bool isVisible = true;

        public bool IsVisible
        {
            get => isVisible;
            private set => this.RaiseAndSetIfChanged(
                ref isVisible, value);
        }

        public EntityViewModel(Entity entity, int tileSize)
        {
            Model = entity;
            Size = tileSize;

            pixelLeft = Model
                .WhenAnyValue(e => e.Position)
                .Select(pos => (double)pos.X * Size)
                .ToProperty(this, x => x.PixelLeft);

            pixelTop = Model
                .WhenAnyValue(e => e.Position)
                .Select(pos => (double)pos.Y * Size)
                .ToProperty(this, x => x.PixelTop);
        }

        public string? SpritePath => GetSpritePath(Model);

        public static string? GetSpritePath(Entity entity) => entity switch
        {
            Player => "/Assets/Sprites/kael_front.png",

            Monster { Symbol: 's' } =>
                "/Assets/Sprites/skeleton.png",

            Monster { Symbol: 'g' } =>
                "/Assets/Sprites/goblin.png",

            Monster { Symbol: 'O' } =>
                "/Assets/Sprites/ork.png",

            Monster { Symbol: 'B' } =>
                "/Assets/Sprites/boss.png",

            _ => null
        };

        public bool HasSprite => SpritePath != null;

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
        }
    }
}
