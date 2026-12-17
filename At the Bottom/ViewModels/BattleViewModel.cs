
using At_the_Bottom.Models;
using ReactiveUI;
using System.Reactive.Linq;
using System.Collections.ObjectModel;

namespace At_the_Bottom.ViewModels
{
    public class BattleViewModel : ReactiveObject
    {
        public Player Player { get; }
        public Monster Enemy { get; }

        public string PlayerName => Player.Name;
        public string EnemyName => Enemy.Name;

        public string? PlayerSpritePath =>
            EntityViewModel.GetSpritePath(Player);
        public string? EnemySpritePath =>
            EntityViewModel.GetSpritePath(Enemy);

        public ObservableCollection<string> BattleLog { get; }
            = new();

        private EnemyIntent currentIntent =
            EnemyIntent.NormalAttack;

        public EnemyIntent CurrentIntent
        {
            get => currentIntent;
            private set => this.RaiseAndSetIfChanged(
                ref currentIntent, value);
        }

        private bool counterAttackReady;

        public bool CounterAttackReady
        {
            get => counterAttackReady;
            private set => this.RaiseAndSetIfChanged(
                ref counterAttackReady, value);
        }

        private readonly ObservableAsPropertyHelper<string>
            enemyIntentText;

        public string EnemyIntentText =>
            enemyIntentText.Value;

        private readonly ObservableAsPropertyHelper<string>
            counterAttackText;

        public string CounterAttackText =>
            counterAttackText.Value;

        public BattleViewModel(Player player, Monster enemy)
        {
            Player = player;
            Enemy = enemy;

            enemyIntentText = this
                .WhenAnyValue(x => x.CurrentIntent)
                .Select(intent => intent switch
                {
                    EnemyIntent.NormalAttack => "Обычная атака",
                    EnemyIntent.HeavyAttack => "Мощная атака (x2)",
                    EnemyIntent.Rest => "Передышка",
                    EnemyIntent.Steal => "Гоблин что-то задумал!!!",
                    _ => "Неизвестно"
                })
                .ToProperty(this, x => x.EnemyIntentText);

            counterAttackText = this
                .WhenAnyValue(x => x.CounterAttackReady)
                .Select(ready => ready
                    ? "Контратака готова! Следующая атака усилена."
                    : "")
                .ToProperty(this, x => x.CounterAttackText);

            AddLog($"Началось сражение с {enemy.Name}.");
        }

        public void PrepareCounterAttack()
        {
            CounterAttackReady = true;
        }

        public void ConsumeCounterAttack()
        {
            CounterAttackReady = false;
        }

        public void AdvanceIntent()
        {
            if (Enemy.Symbol == 'g' &&
                Random.Shared.Next(100) < 60)
            {
                CurrentIntent = EnemyIntent.Steal;
            }
            else
            {
                CurrentIntent = CurrentIntent switch
                {
                    EnemyIntent.NormalAttack =>
                        EnemyIntent.HeavyAttack,

                    EnemyIntent.HeavyAttack =>
                        EnemyIntent.Rest,

                    _ => EnemyIntent.NormalAttack
                };
            }
        }

        public void AddLog(string message)
        {
            BattleLog.Insert(0, message);

            if (BattleLog.Count > 5)
                BattleLog.RemoveAt(5);
        }
    }
}
