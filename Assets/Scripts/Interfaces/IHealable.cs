namespace BastionCore.Interfaces
{
    // OOP Interface (GI161 Week 3): Healing contract implemented by both HeroBase and MainTower.
    public interface IHealable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        bool NeedsHealing { get; }
        void Heal(float amount);
    }
}
