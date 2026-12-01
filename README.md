# Bastion Core — Endless Wave Tower Defense (Unity 6 · 2D Pixel Art)

> **Data Structures & Object-Oriented Programming for Games (GI161)**  
> **Game Jam:** [Data Structures for Game 2026 (itch.io)](https://itch.io/jam/data-structures-for-game-2026)

**Bastion Core** is a 2D pixel-art endless wave tower defense game inspired by the Chiaroscuro Belle Époque aesthetic of *Clair Obscur: Expedition 33*. Defend the central **Monolith Core** against 360° waves of Nevrons, deploy random **Hero Cards** anywhere on the battlefield live during combat, command walking Heroes while monsters prioritize attacking Heroes first, draft **1 of 3 random Expedition Perks every 5 waves**, and battle the **Paintress Sovereign Boss** every 10 waves.

---

## Core OOP & Data Structures Architecture

| Concept / Data Structure | Implementation in Bastion Core | Gameplay Role |
| :--- | :--- | :--- |
| **Abstraction & Inheritance** | `DefenderBase` → `MainTower`, `HeroBase` → `PaladinHero`, `FrostHero`, `ArcherHero`, `MageHero`, `LightningHero`, `HealerHero`<br>`EnemyBase` → `GruntEnemy`, `RunnerEnemy`, `TankEnemy`, `BossEnemy` | Shared targeting, cooldown, health, and upgrade logic across 6 Hero classes (2 Melee Tanks/Bruisers, 3 Ranged DPS, 1 Healer) and 4 Enemy classes. |
| **Polymorphism** | `PerformAttack(EnemyBase)`, `TryPerformSupportAction()`, `MoveBehavior(float)`, `TakeDamage(float)`, `OnReachTower(...)` | Melee Sword Cleave + Knockback (`PaladinHero`, 420 HP, 30% armor), Melee Frost Halberd Cleave (`FrostHero`, 310 HP, 15% armor + slow), Ranged Bow/AoE Fireball/Chain Lightning, and Healer (`IHealable`). |
| **Multiple Interface Implementation** | `HeroBase` inherits `DefenderBase` (`IUpgradeable`) **and** implements both `IDamageable` and `IHealable`; `MainTower` implements `IDamageable` and `IHealable` | Heroes have HP, take melee damage from monsters (which prioritize Heroes first via `IDamageable`), get healed by `HealerHero` via `IHealable`, walk/kite/charge dynamically, and upgrade via `IUpgradeable`. |
| **Factory Method Pattern (GoF)** | `abstract class HeroFactory` → `PaladinHeroFactory`, `ArcherHeroFactory`, `MageHeroFactory`, `LightningHeroFactory`, `FrostHeroFactory`, `HealerHeroFactory` | Eliminates `switch-case` object creation; each `HeroCardData` holds its concrete `HeroFactory` creator. |
| **Delegates & Events (Observer)** | `event Action<...>` in `EconomyManager`, `WaveManager`, `GameManager`, `MainTower`; `Action<GameManager>` in `UpgradeCardData` | Fully decouples gameplay state from UI and encapsulates post-wave Relic effects. |
| **Data Structure: `Queue<T>`** | `WaveManager` (`Queue<EnemySpawnEntry>`) | FIFO wave scheduling for progressive enemy spawning and Wave 10/20/30 Boss entrances. |
| **Data Structure: `Dictionary<K, Queue<V>>`** | `ObjectPoolManager` | O(1) Object Pooling for enemies, projectiles, lightning beams, AoE rings, and floating damage popups for smooth WebGL performance. |
| **Data Structure: `Dictionary<Enum, T>`** | `MainTower` (`Dictionary<TowerStatType, TowerUpgradeStat>`) | Modular 4-stat Monolith upgrade scaling (`Damage`, `FireRate`, `Range`, `MaxHealth`). |
| **Data Structure: `List<T>` + Fisher-Yates Shuffle** | `HeroCardDeck` & `UpgradeCardDeck` | Unbiased random draws for live combat Hero Cards and Post-Wave 3-Card Expedition Relic drafts. |

---

## Class Diagram

```mermaid
classDiagram
    direction TB

    class IDamageable {
        <<interface>>
        +float CurrentHealth
        +float MaxHealth
        +bool IsAlive
        +TakeDamage(float amount)
    }

    class IHealable {
        <<interface>>
        +bool NeedsHealing
        +Heal(float amount)
    }

    class IUpgradeable {
        <<interface>>
        +string DisplayName
        +int Level
        +int MaxLevel
        +GetUpgradeCost() int
        +CanUpgrade() bool
        +TryUpgrade() bool
    }

    class ITargetingStrategy {
        <<interface>>
        +string StrategyName
        +SelectTarget(Vector2 origin, float range, IReadOnlyList~EnemyBase~ enemies) EnemyBase
    }

    ITargetingStrategy <|.. ClosestTargetStrategy
    ITargetingStrategy <|.. StrongestTargetStrategy
    ITargetingStrategy <|.. LowestHpTargetStrategy

    class HeroFactory {
        <<abstract>>
        +CreateCardData()* HeroCardData
        #AddConcreteHeroComponent(GameObject go)* HeroBase
        +SpawnHero(...) HeroBase
    }
    HeroFactory <|-- PaladinHeroFactory
    HeroFactory <|-- ArcherHeroFactory
    HeroFactory <|-- MageHeroFactory
    HeroFactory <|-- LightningHeroFactory
    HeroFactory <|-- FrostHeroFactory
    HeroFactory <|-- HealerHeroFactory

    class DefenderBase {
        <<abstract>>
        #float damage
        #float fireRate
        #float attackRange
        #ITargetingStrategy targetingStrategy
        #PerformAttack(EnemyBase target)*
    }

    IUpgradeable <|.. DefenderBase
    DefenderBase --> ITargetingStrategy
    DefenderBase <|-- MainTower
    IDamageable <|.. MainTower
    IHealable <|.. MainTower
    DefenderBase <|-- HeroBase
    IDamageable <|.. HeroBase
    IHealable <|.. HeroBase
    HeroBase <|-- PaladinHero
    HeroBase <|-- ArcherHero
    HeroBase <|-- MageHero
    HeroBase <|-- LightningHero
    HeroBase <|-- FrostHero
    HeroBase <|-- HealerHero
    HealerHero ..> IHealable : heals allies
    HeroFactory ..> HeroBase : creates

    class EnemyBase {
        <<abstract>>
        #float currentHealth
        #float maxHealth
        #MoveBehavior(float dt)
        +TakeDamage(float amount)
        #OnReachTower(MainTower tower, float dt)
    }
    IDamageable <|.. EnemyBase
    EnemyBase <|-- GruntEnemy
    EnemyBase <|-- RunnerEnemy
    EnemyBase <|-- TankEnemy
    EnemyBase <|-- BossEnemy

    GameManager --> WaveManager
    GameManager --> EconomyManager
    GameManager --> MainTower
    GameManager --> HeroCardDeck
    GameManager --> UpgradeCardDeck
    WaveManager --> ObjectPoolManager
```

---

## Project Structure

```text
Assets/
├── Scenes/
│   └── BastionCore.unity
└── Scripts/
    ├── Core/         (BastionPalette, GameState, GameManager, EconomyManager, ObjectPoolManager, ProceduralAudioManager)
    ├── Interfaces/   (IDamageable, IUpgradeable, ITargetingStrategy)
    ├── Strategies/   (ClosestTargetStrategy, StrongestTargetStrategy, LowestHpTargetStrategy)
    ├── Factories/    (HeroFactory, ArcherHeroFactory, MageHeroFactory, LightningHeroFactory, FrostHeroFactory)
    ├── Combat/       (DefenderBase, MainTower, HeroBase, HeroSubclasses, HeroCardDeck, UpgradeCardDeck, HeroSlot, Projectile)
    ├── Enemies/      (EnemyBase, EnemySubclasses, EnemyTypes, WaveManager)
    ├── Visuals/      (ProceduralSpriteFactory, ArenaRenderer, FloatingTextManager, CameraFeedback)
    └── UI/           (UIHelper, BastionUIController, GameBootstrapper)
```

## Built With
- **Engine:** Unity `6000.3.8f1` (2D URP + `PixelPerfectCamera` + WebGL)
- **Language:** C# (.NET)
