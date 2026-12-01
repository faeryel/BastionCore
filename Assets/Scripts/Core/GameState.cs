namespace BastionCore.Core
{
    /// <summary>
    /// Single state machine enum governing the entire game flow and UI shell.
    /// </summary>
    public enum GameState
    {
        Title,
        WaveCombat,
        UpgradePhase,
        Paused,
        GameOver
    }
}
