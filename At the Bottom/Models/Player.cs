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

        public const int PotionPrice = 15;
        public const int HealthPrice = 35;
        public const int DamagePrice = 50;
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
                ShopItem.MaxHealth => HealthPrice,
                ShopItem.Damage => DamagePrice,
                _ => -1
            };

            if (!IsAlive || price < 0 || Gold < price)
                return false;

            switch (item)
            {
                case ShopItem.Potion:
                    Potions++;
                    break;

                case ShopItem.MaxHealth:
                    IncreaseMaxHealth(5);
                    break;

                case ShopItem.Damage:
                    IncreaseDamage(1);
                    break;
            }

            Gold -= price;
            return true;
        }
    }
}
