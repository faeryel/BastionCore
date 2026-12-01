namespace BastionCore.Interfaces
{
    /// <summary>
    /// OOP Interface: Unified upgrade contract implemented by MainTower and all HeroBase subclasses.
    /// The upgrade UI interacts with any selected unit via IUpgradeable without type-checking.
    /// </summary>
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
