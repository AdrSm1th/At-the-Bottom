using At_the_Bottom.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace At_the_Bottom.ViewModels
{
    public class BattleViewModel : ObservableObject
    {
        public Player Player { get; }
        public Monster Enemy { get; }

        public string PlayerName => Player.Name;
        public string EnemyName => Enemy.Name;

        public int PlayerHealth => Player.Health;
        public int PlayerMaxHealth => Player.MaxHealth;

        public ObservableCollection<string> BattleLog { get; } = new();

        public int EnemyHealth => Enemy.Health;
        public int EnemyMaxHealth => Enemy.MaxHealth;

        private EnemyIntent currentIntent = EnemyIntent.NormalAttack;

        public EnemyIntent CurrentIntent
        {
            get => currentIntent;

            private set
            {
                if (SetProperty(ref currentIntent, value))
                    OnPropertyChanged(nameof(EnemyIntentText));
            }
        }
        public string EnemyIntentText => CurrentIntent switch
        {
            EnemyIntent.NormalAttack => "Обычная атака",
            EnemyIntent.HeavyAttack => "Мощная атака (x2)",
            EnemyIntent.Rest => "Передышка",
            EnemyIntent.Steal => "Гоблин что-то задумал!!!",
            _ => "Неизвестно"
        };

        private bool counterAttackReady;
        public bool CounterAttackReady
        {
            get => counterAttackReady;

            private set
            {
                if (SetProperty(ref counterAttackReady, value))
                    OnPropertyChanged(nameof(CounterAttackText));
            }
        }
        public string CounterAttackText =>
            CounterAttackReady
                ? "Контратака готова! Следующая атака усилена."
                : "";
        public BattleViewModel(Player player, Monster enemy)
        {
            Player = player;
            Enemy = enemy;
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
                    EnemyIntent.NormalAttack => EnemyIntent.HeavyAttack,
                    EnemyIntent.HeavyAttack => EnemyIntent.Rest,
                    _ => EnemyIntent.NormalAttack
                };
            }

            OnPropertyChanged(nameof(EnemyIntentText));
        }

        public void AddLog(string message)
        {
            BattleLog.Insert(0, message);

            if (BattleLog.Count > 5)
            {
                BattleLog.RemoveAt(5);
            }
        }

        public void RefreshHealth()
        {
            OnPropertyChanged(nameof(PlayerHealth));
            OnPropertyChanged(nameof(EnemyHealth));
        }
    }
}
