namespace BastionCore.Interfaces
{
    // OOP Interface: Unified upgrade contract implemented by MainTower and all HeroBase subclasses.
    public interface IUpgradeable
    {
        string DisplayName { get; }
        int Level { get; }
        int MaxLevel { get; }
        int GetUpgradeCost();
        bool CanUpgrade();
        bool TryUpgrade();
        string GetUpgradeSummary();
    }
}
