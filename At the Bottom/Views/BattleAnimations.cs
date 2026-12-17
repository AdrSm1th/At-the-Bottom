using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace At_the_Bottom.Views
{
    public static class BattleAnimations
    {
        public static void Attack(
            Image attacker,
            Image defender,
            double offset)
        {
            Move(attacker, offset);
            Flash(defender);
        }

        private static void Move(Image image, double offset)
        {
            var transform = new TranslateTransform();
            image.RenderTransform = transform;

            var animation = new DoubleAnimation
            {
                From = 0,
                To = offset,
                Duration = TimeSpan.FromMilliseconds(120),
                AutoReverse = true,
                FillBehavior = FillBehavior.Stop
            };

            transform.BeginAnimation(
                TranslateTransform.XProperty,
                animation
            );
        }

        private static void Flash(Image image)
        {
            var animation = new DoubleAnimation
            {
                From = 1,
                To = 0.3,
                BeginTime = TimeSpan.FromMilliseconds(120),
                Duration = TimeSpan.FromMilliseconds(50),
                AutoReverse = true,
                RepeatBehavior = new RepeatBehavior(2),
                FillBehavior = FillBehavior.Stop
            };

            image.BeginAnimation(
                UIElement.OpacityProperty,
                animation
            );
        }
    }
}