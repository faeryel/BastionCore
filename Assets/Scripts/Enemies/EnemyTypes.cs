namespace BastionCore.Enemies
{
    public enum EnemyType
    {
        Grunt,
        Runner,
        Tank,
        Boss
    }

    /// <summary>
    /// Value struct stored inside WaveManager's Queue&lt;EnemySpawnEntry&gt; for FIFO wave spawning.
    /// </summary>
    public readonly struct EnemySpawnEntry
    {
        public readonly EnemyType Type;
        public readonly float Delay;
        public readonly float HealthMultiplier;
        public readonly float SpeedMultiplier;

        public EnemySpawnEntry(EnemyType type, float delay, float healthMultiplier, float speedMultiplier)
        {
            Type = type;
            Delay = delay;
            HealthMultiplier = healthMultiplier;
            SpeedMultiplier = speedMultiplier;
        }
    }
}
