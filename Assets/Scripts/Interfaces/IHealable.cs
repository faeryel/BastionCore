namespace BastionCore.Interfaces
{
    /// <summary>
    /// OOP Interface (GI161 Week 3): Healing contract implemented by both HeroBase and MainTower.
    /// Allows HealerHero to restore HP to any wounded ally polymorphically without type-checking.
    /// </summary>
    public interface IHealable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        bool NeedsHealing { get; }
        void Heal(float amount);
    }
}
