using System.Collections.Generic;
using BastionCore.Enemies;
using UnityEngine;

namespace BastionCore.Interfaces
{
    // OOP Strategy Pattern Interface: Allows defenders (MainTower and Heroes) to dynamically swap targeting algorithms at runtime.
    public interface ITargetingStrategy
    {
        string StrategyName { get; }
        EnemyBase SelectTarget(Vector2 origin, float range, IReadOnlyList<EnemyBase> activeEnemies);
    }
}
