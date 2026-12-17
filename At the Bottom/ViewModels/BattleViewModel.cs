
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

        private bool hasBoneArmor;
        public bool HasBoneArmor
        {
            get => hasBoneArmor;
            private set => this.RaiseAndSetIfChanged(
                ref hasBoneArmor, value);
        }

        private bool isEnraged;
        public bool IsEnraged
        {
            get => isEnraged;
            private set => this.RaiseAndSetIfChanged(
                ref isEnraged, value);
        }

        public int BossPhase { get; private set; } = 1;
        public int BossHealCount { get; private set; }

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

            UpdateEnemyState();


            enemyIntentText = this.WhenAnyValue(
                x => x.CurrentIntent,
                x => x.HasBoneArmor,
                x => x.IsEnraged,
                (intent, armor, rage) =>
                {
                    string text = intent switch
                    {
                        EnemyIntent.NormalAttack => "Обычная атака",
                        EnemyIntent.HeavyAttack => "Мощная атака (x2)",
                        EnemyIntent.Rest => "Передышка",
                        EnemyIntent.Steal => "Гоблин что-то задумал!!!",
                        EnemyIntent.BoneArmor => "Восстановление брони",
                        EnemyIntent.Heal => "Восстановление здоровья",
                        _ => "Неизвестно"
                    };

                    if (armor)
                        text += "\nКостяная броня активна";

                    if (rage)
                        text += "\nЯрость: +50% к урону";

                    return text;
                }
            ).ToProperty(this, x => x.EnemyIntentText);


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
            UpdateEnemyState();

            if (Enemy.Symbol == 'g' &&
                Random.Shared.Next(100) < 60)
            {
                CurrentIntent = EnemyIntent.Steal;
                return;
            }

            if (IsEnraged)
            {
                CurrentIntent = CurrentIntent == EnemyIntent.HeavyAttack
                    ? EnemyIntent.NormalAttack
                    : EnemyIntent.HeavyAttack;

                return;
            }

            CurrentIntent = CurrentIntent switch
            {
                EnemyIntent.NormalAttack =>
                    EnemyIntent.HeavyAttack,

                EnemyIntent.HeavyAttack =>
                    EnemyIntent.Rest,

                _ => EnemyIntent.NormalAttack
            };

            if (CurrentIntent == EnemyIntent.Rest)
            {
                if (Enemy.Symbol == 's')
                {
                    CurrentIntent = EnemyIntent.BoneArmor;
                }
                else if (Enemy is Boss &&
                         BossPhase == 2 &&
                         BossHealCount < 2)
                {
                    CurrentIntent = EnemyIntent.Heal;
                }
            }
        }


        public void AddLog(string message)
        {
            BattleLog.Insert(0, message);

            if (BattleLog.Count > 5)
                BattleLog.RemoveAt(5);
        }

        public void RestoreBoneArmor()
        {
            HasBoneArmor = true;
            AddLog("Скелет восстанавливает костяную броню!");
        }

        public bool TryBlockAttack()
        {
            if (!HasBoneArmor)
                return false;

            HasBoneArmor = false;

            AddLog("Костяная броня полностью поглотила атаку!");

            return true;
        }

        private void UpdateEnemyState()
        {
            double healthRatio =
                (double)Enemy.Health / Enemy.MaxHealth;

            if (Enemy.Symbol == 'O' &&
                !IsEnraged &&
                healthRatio <= 0.5)
            {
                IsEnraged = true;
                AddLog("Орк впадает в ярость!");
            }

            if (Enemy is not Boss)
                return;

            if (healthRatio <= 0.3 && BossPhase < 3)
            {
                BossPhase = 3;
                IsEnraged = true;

                AddLog("Страж глубин высвобождает свою силу!");
            }
            else if (healthRatio <= 0.7 && BossPhase < 2)
            {
                BossPhase = 2;

                AddLog("Страж глубин пробуждается!");
            }
        }

        public void HealBoss()
        {
            if (BossHealCount >= 2)
                return;

            int oldHealth = Enemy.Health;

            int healAmount = (int)Math.Ceiling(
                Enemy.MaxHealth * 0.1
            );

            Enemy.Heal(healAmount);

            BossHealCount++;

            AddLog(
                $"Страж глубин восстанавливает " +
                $"{Enemy.Health - oldHealth} HP!"
            );
        }
    }
}
