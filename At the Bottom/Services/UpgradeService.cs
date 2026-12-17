
using At_the_Bottom.Models;

namespace At_the_Bottom.Services
{
    public class UpgradeService
    {
        public UpgradeOffer[] GenerateOffers()
        {
            UpgradeType[] types =
                Enum.GetValues<UpgradeType>();

            Random.Shared.Shuffle(types);

            return types
                .Take(3)
                .Select(CreateOffer)
                .ToArray();
        }

        private UpgradeRarity RollRarity()
        {
            int roll = Random.Shared.Next(100);

            return roll switch
            {
                < 2 => UpgradeRarity.Legendary,
                < 10 => UpgradeRarity.Epic,
                < 35 => UpgradeRarity.Rare,
                _ => UpgradeRarity.Common
            };
        }

        private UpgradeOffer CreateOffer(UpgradeType type)
        {
            UpgradeRarity rarity = RollRarity();

            int multiplier = rarity switch
            {
                UpgradeRarity.Common => 1,
                UpgradeRarity.Rare => 2,
                UpgradeRarity.Epic => 3,
                UpgradeRarity.Legendary => 4,
                _ => 1
            };

            return type switch
            {
                UpgradeType.Health => new(
                    type, "Живучесть",
                    $"+{5 * multiplier} к максимальному HP",
                    rarity, 5 * multiplier),

                UpgradeType.Damage => new(
                    type, "Сила",
                    $"+{multiplier} к урону",
                    rarity, multiplier),

                UpgradeType.Defense => new(
                    type, "Стойкость",
                    $"+{multiplier} к защите",
                    rarity, multiplier),

                UpgradeType.Alchemy => new(
                    type, "Алхимик",
                    $"+{2 * multiplier} HP при лечении зельем",
                    rarity, 2 * multiplier),

                UpgradeType.Luck => new(
                    type, "Удача",
                    $"+{20 * multiplier}% к базовой награде золотом",
                    rarity, 20 * multiplier),

                UpgradeType.CounterAttack => new(
                    type, "Мастер контратаки",
                    $"+{2 * multiplier} к бонусу контратаки",
                    rarity, 2 * multiplier),

                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
}
