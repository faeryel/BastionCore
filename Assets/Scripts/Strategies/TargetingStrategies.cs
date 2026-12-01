using System.Collections.Generic;
using BastionCore.Enemies;
using BastionCore.Interfaces;
using UnityEngine;

namespace BastionCore.Strategies
{
    /// <summary>
    /// Strategy Pattern Concrete Class: Selects the closest living enemy within attack range.
    /// </summary>
    public sealed class ClosestTargetStrategy : ITargetingStrategy
    {
        public string StrategyName => "Closest";

        public EnemyBase SelectTarget(Vector2 origin, float range, IReadOnlyList<EnemyBase> activeEnemies)
        {
            EnemyBase best = null;
            float bestSqrDist = range * range;

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyBase enemy = activeEnemies[i];
                if (enemy == null || !enemy.IsAlive || !enemy.gameObject.activeInHierarchy) continue;

                float sqrDist = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (sqrDist <= bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    best = enemy;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// Strategy Pattern Concrete Class: Prioritizes the enemy with the highest current HP (ideal for Boss/Tank).
    /// </summary>
    public sealed class StrongestTargetStrategy : ITargetingStrategy
    {
        public string StrategyName => "Strongest";

        public EnemyBase SelectTarget(Vector2 origin, float range, IReadOnlyList<EnemyBase> activeEnemies)
        {
            EnemyBase best = null;
            float highestHp = -1f;
            float rangeSqr = range * range;

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyBase enemy = activeEnemies[i];
                if (enemy == null || !enemy.IsAlive || !enemy.gameObject.activeInHierarchy) continue;

                float sqrDist = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (sqrDist <= rangeSqr && enemy.CurrentHealth > highestHp)
                {
                    highestHp = enemy.CurrentHealth;
                    best = enemy;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// Strategy Pattern Concrete Class: Prioritizes the enemy with the lowest current HP to finish kills quickly.
    /// </summary>
    public sealed class LowestHpTargetStrategy : ITargetingStrategy
    {
        public string StrategyName => "Lowest HP";

        public EnemyBase SelectTarget(Vector2 origin, float range, IReadOnlyList<EnemyBase> activeEnemies)
        {
            EnemyBase best = null;
            float lowestHp = float.MaxValue;
            float rangeSqr = range * range;

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyBase enemy = activeEnemies[i];
                if (enemy == null || !enemy.IsAlive || !enemy.gameObject.activeInHierarchy) continue;

                float sqrDist = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (sqrDist <= rangeSqr && enemy.CurrentHealth < lowestHp)
                {
                    lowestHp = enemy.CurrentHealth;
                    best = enemy;
                }
            }

            return best;
        }
    }
}
