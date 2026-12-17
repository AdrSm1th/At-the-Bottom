namespace At_the_Bottom.Models
{
    public record UpgradeOffer(
        UpgradeType Type,
        string Name,
        string Description,
        UpgradeRarity Rarity,
        int Amount
    )
    {
        public string RarityName => Rarity switch
        {
            UpgradeRarity.Common => "Обычное",
            UpgradeRarity.Rare => "Редкое",
            UpgradeRarity.Epic => "Эпическое",
            UpgradeRarity.Legendary => "Легендарное",
            _ => ""
        };

        public string RarityColor => Rarity switch
        {
            UpgradeRarity.Common => "#B0B0B0",
            UpgradeRarity.Rare => "#518FDF",
            UpgradeRarity.Epic => "#AE76E5",
            UpgradeRarity.Legendary => "#E5B343",
            _ => "#FFFFFF"
        };
    }
}