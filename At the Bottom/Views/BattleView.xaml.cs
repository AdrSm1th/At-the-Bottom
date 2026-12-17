
using At_the_Bottom.ViewModels;
using ReactiveUI;
using System.Reactive.Linq;
using System.Reactive.Disposables;
using System.Windows.Controls;

namespace At_the_Bottom.Views
{
    public partial class BattleView : UserControl
    {
        private readonly CompositeDisposable
            subscriptions = new();

        public BattleView()
        {
            InitializeComponent();

            Loaded += (_, _) => SubscribeToAnimations();
            Unloaded += (_, _) => subscriptions.Clear();

            DataContextChanged += (_, _) =>
            {
                if (IsLoaded)
                    SubscribeToAnimations();
            };
        }

        private void SubscribeToAnimations()
        {
            subscriptions.Clear();

            if (DataContext is not GameViewModel vm)
                return;

            vm.WhenAnyValue(x => x.IsPlayerAttacking)
                .Where(attacking => attacking)
                .Subscribe(_ => BattleAnimations.Attack(
                    PlayerSprite, EnemySprite, 60))
                .DisposeWith(subscriptions);

            vm.WhenAnyValue(x => x.IsEnemyAttacking)
                .Where(attacking => attacking)
                .Subscribe(_ => BattleAnimations.Attack(
                    EnemySprite, PlayerSprite, -60))
                .DisposeWith(subscriptions);
        }
    }
}
