namespace BastionCore.Core
{
    // Single state machine enum governing the entire game flow and UI shell.
    public enum GameState
    {
        Title,
        WaveCombat,
        UpgradePhase,
        Paused,
        GameOver
    }
}
