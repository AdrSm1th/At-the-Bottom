namespace At_the_Bottom.Models
{
    public class Player(Position pos) : Entity(pos, '@', "Каэль", 20, 4)
    {
        public int Experience { get; private set; } = 0;
        public int Gold { get; private set; } = 0;
        public int Potions { get; private set; } = 2;
        public int Level { get; private set; } = 1;
        public int UpgradePoints { get; private set; } = 0;
        public int ExperienceToNextLevel => Level * 20;

        public int TheftProtectionCharges { get; private set; } = 0;

        public bool TorchForNextFloor { get; private set; } = false;
        public bool TorchActive { get; private set; } = false;

        public const int PotionPrice = 15;
        public const int PursePrice = 20;
        public const int TorchPrice = 10;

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

        public bool TryUpgrade(UpgradeType type)
        {
            if (UpgradePoints <= 0)
            { 
                return false;
            }

            switch (type)
            {
                case UpgradeType.Health:
                    IncreaseMaxHealth(5);
                    break;

                case UpgradeType.Damage:
                    IncreaseDamage(1);
                    break;

                case UpgradeType.Defense:
                    IncreaseDefense(1);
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

            Heal(6);
            Potions--;

            return true;
        }


        public bool TryBuy(ShopItem item)
        {
            int price = item switch
            {
                ShopItem.Potion => PotionPrice,
                ShopItem.LockedPurse => PursePrice,
                ShopItem.Torch => TorchPrice,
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
