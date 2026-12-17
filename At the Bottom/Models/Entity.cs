using ReactiveUI;

namespace At_the_Bottom.Models
{
    public class Entity(
        Position pos,
        char symbol,
        string name,
        int maxHealth,
        int damage) : ReactiveObject
    {
        private Position position = pos;
        public Position Position
        {
            get => position;
            set => this.RaiseAndSetIfChanged(ref position, value);
        }

        public char Symbol { get; } = symbol;
        public string Name { get; } = name;
        private int maxHealthValue = maxHealth;
        public int MaxHealth
        {
            get => maxHealthValue;
            private set => this.RaiseAndSetIfChanged(
                ref maxHealthValue, value);
        }

        private int health = maxHealth;
        public int Health
        {
            get => health;
            private set => this.RaiseAndSetIfChanged(ref health, value);
        }

        private int damageValue = damage;
        public int Damage
        {
            get => damageValue;
            private set => this.RaiseAndSetIfChanged(
                ref damageValue, value);
        }

        private int defense = 0;
        public int Defense
        {
            get => defense;
            private set => this.RaiseAndSetIfChanged(ref defense, value);
        }
        public bool IsAlive => Health > 0;

        public void TakeDamage(int amount)
        {
            if (amount <= 0)
                return;

            Health = Math.Max(0, Health - amount);
        }

        public void IncreaseMaxHealth(int amount)
        {
            MaxHealth += amount;
            Health += amount;
        }

        public void IncreaseDamage(int amount)
        {
            Damage += amount;
        }

        public void IncreaseDefense(int amount)
        {
            Defense += amount;
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || !IsAlive)
                return;

            Health = Math.Min(MaxHealth, Health + amount);
        }
    }
}
