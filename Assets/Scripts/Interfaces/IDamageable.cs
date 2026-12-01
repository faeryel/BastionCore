namespace BastionCore.Interfaces
{
    /// <summary>
    /// OOP Interface: Unified combat damage contract implemented by both MainTower and EnemyBase.
    /// Enables projectiles, explosions, and enemies to deal damage polymorphically.
    /// </summary>
    public interface IDamageable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        bool IsAlive { get; }
        void TakeDamage(float amount);
    }
}
