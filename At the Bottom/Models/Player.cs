using ReactiveUI;
using System.Reactive.Concurrency;
using System.Reactive.Linq;

namespace At_the_Bottom.Models
{
    public class Player : Entity
    {
        public Player(Position pos)
        : base(pos, '@', "Каэль", 20, 4)
        {
            experienceToNextLevel = this
                .WhenAnyValue(p => p.Level)
                .Select(level => level * 20)
                .ToProperty(
                    this,
                    p => p.ExperienceToNextLevel,
                    initialValue: 20,
                    scheduler: ImmediateScheduler.Instance
                );
        }

        private readonly ObservableAsPropertyHelper<int>
            experienceToNextLevel;
        public int ExperienceToNextLevel =>
            experienceToNextLevel.Value;

        private int experience = 0;
        public int Experience
        {
            get => experience;
            private set => this.RaiseAndSetIfChanged(
                ref experience, value);
        }

        private int gold = 0;
        public int Gold
        {
            get => gold;
            private set => this.RaiseAndSetIfChanged(ref gold, value);
        }

        private int potions = 2;
        public int Potions
        {
            get => potions;
            private set => this.RaiseAndSetIfChanged(
                ref potions, value);
        }

        public int PotionHealAmount { get; private set; } = 6;

        public int GoldBonusPercent { get; private set; } = 0;

        public int CounterAttackBonus { get; private set; } = 0;

        private int level = 1;
        public int Level
        {
            get => level;
            private set => this.RaiseAndSetIfChanged(
                ref level, value);
        }

        private int upgradePoints = 0;
        public int UpgradePoints
        {
            get => upgradePoints;
            private set => this.RaiseAndSetIfChanged(
                ref upgradePoints, value);
        }

        private int theftProtectionCharges = 0;
        public int TheftProtectionCharges
        {
            get => theftProtectionCharges;
            private set => this.RaiseAndSetIfChanged(
                ref theftProtectionCharges, value);
        }

        private bool torchForNextFloor;
        public bool TorchForNextFloor
        {
            get => torchForNextFloor;
            private set => this.RaiseAndSetIfChanged(
                ref torchForNextFloor, value);
        }

        private bool torchActive = false;
        public bool TorchActive
        {
            get => torchActive;
            private set => this.RaiseAndSetIfChanged(
                ref torchActive, value);
        }

        private int smokeBombs;
        public int SmokeBombs
        {
            get => smokeBombs;
            private set => this.RaiseAndSetIfChanged(
                ref smokeBombs, value);
        }

        public const int PotionPrice = 15;
        public const int PursePrice = 20;
        public const int TorchPrice = 10;
        public const int SmokeBombPrice = 25;

        public int GetGoldReward(int baseGold)
        {
            return baseGold + baseGold * GoldBonusPercent / 100;
        }

        public void AddRewards(int experience, int gold)
        {
            Experience += Math.Max(0, experience);
            Gold += Math.Max(0, gold);

            while (Experience >= ExperienceToNextLevel)
            {
                Experience -= ExperienceToNextLevel;
                Level++;
                UpgradePoints++;
            }
        }

        public bool TryUpgrade(UpgradeType type, int amount)
        {
            if (UpgradePoints <= 0 || amount <= 0)
                return false;

            switch (type)
            {
                case UpgradeType.Health:
                    IncreaseMaxHealth(amount);
                    break;

                case UpgradeType.Damage:
                    IncreaseDamage(amount);
                    break;

                case UpgradeType.Defense:
                    IncreaseDefense(amount);
                    break;

                case UpgradeType.Alchemy:
                    PotionHealAmount += amount;
                    break;

                case UpgradeType.Luck:
                    GoldBonusPercent += amount;
                    break;

                case UpgradeType.CounterAttack:
                    CounterAttackBonus += amount;
                    break;

                default:
                    return false;
            }

            Heal(MaxHealth);
            UpgradePoints--;

            return true;
        }

        public bool TryUsePotion()
        {
            if (Potions <= 0 || Health == MaxHealth)
                return false;

            Heal(PotionHealAmount);
            Potions--;

            return true;
        }

        public bool TryUseSmokeBomb()
        {
            if (SmokeBombs <= 0)
                return false;

            SmokeBombs--;
            return true;
        }

        public bool TryBuy(ShopItem item)
        {
            int price = item switch
            {
                ShopItem.Potion => PotionPrice,
                ShopItem.LockedPurse => PursePrice,
                ShopItem.Torch => TorchPrice,
                ShopItem.SmokeBomb => SmokeBombPrice,
                _ => -1
            };

            if (price < 0 || Gold < price)
                return false;

            if (item == ShopItem.Torch && TorchForNextFloor)
                return false;

            Gold -= price;

            switch (item)
            {
                case ShopItem.Potion:
                    Potions++;
                    break;

                case ShopItem.LockedPurse:
                    TheftProtectionCharges += 3;
                    break;

                case ShopItem.Torch:
                    TorchForNextFloor = true;
                    break;

                case ShopItem.SmokeBomb:
                    SmokeBombs++;
                    break;
            }

            return true;
        }


        public int LoseGold(int amount)
        {
            if (amount <= 0)
                return 0;

            int stolen = Math.Min(Gold, amount);
            Gold -= stolen;

            return stolen;
        }

        public bool TryBlockTheft()
        {
            if (TheftProtectionCharges <= 0)
                return false;

            TheftProtectionCharges--;
            return true;
        }

        public void EnterFloor()
        {
            TorchActive = TorchForNextFloor;
            TorchForNextFloor = false;
        }
    }
}
