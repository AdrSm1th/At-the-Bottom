
namespace At_the_Bottom.Models
{
    public record VictoryResult(
        int Experience,
        int RewardGold,
        int StolenGold
    )
    {
        public int NetGold => RewardGold - StolenGold;

        public string NetGoldText =>
            NetGold > 0 ? $"+{NetGold}" : NetGold.ToString();

        public bool WasRobbed => StolenGold > 0;
    }
}
