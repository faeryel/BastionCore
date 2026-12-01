# Bastion Core — Endless Wave Tower Defense (Unity 6 · 2D Pixel Art)

> **Data Structures & Object-Oriented Programming for Games (GI161)**  
> **Game Jam:** [Data Structures for Game 2026 (itch.io)](https://itch.io/jam/data-structures-for-game-2026)

**Bastion Core** is a 2D pixel-art endless wave tower defense game inspired by the Chiaroscuro Belle Époque aesthetic of *Clair Obscur: Expedition 33*. Defend the central **Monolith Core** against 360° waves of Nevrons, deploy random **Hero Cards** anywhere on the battlefield live during combat, command walking Heroes while monsters prioritize attacking Heroes first, draft **1 of 3 random Expedition Perks every 5 waves**, and battle the **Paintress Sovereign Boss** every 10 waves.

---

## Core OOP & Data Structures Architecture

| Concept / Data Structure | Implementation in Bastion Core | Gameplay Role |
| :--- | :--- | :--- |
| **Abstraction & Inheritance** | `DefenderBase` → `MainTower`, `HeroBase` → `ArcherHero`, `MageHero`, `LightningHero`, `FrostHero`<br>`EnemyBase` → `GruntEnemy`, `RunnerEnemy`, `TankEnemy`, `BossEnemy` | Shared targeting, cooldown, health, and upgrade logic with clean subclass specialization. |
| **Polymorphism** | `PerformAttack(EnemyBase)`, `MoveBehavior(float)`, `TakeDamage(float)`, `OnReachTower(...)` | Distinct Hero attacks (rapid arrows, AoE ember burst, 3-target chain lightning, 45% frost slow) and Enemy behaviors (evasive zig-zag weave, 30% armor reduction, Boss minion summon & siege slams). |
| **Multiple Interface Implementation** | `HeroBase` inherits `DefenderBase` (`IUpgradeable`) **and** implements `IDamageable` | Heroes have HP, take melee damage from monsters (which target Heroes first via `IDamageable`), walk/kite dynamically, and upgrade polymorphically. |
| **Interfaces** | `IDamageable`, `IUpgradeable`, `ITargetingStrategy` | Shared by `MainTower`, `HeroBase`, and `EnemyBase` — monsters prioritize `HeroBase` first and fall back to `MainTower` polymorphically. |
| **Strategy Pattern (GoF)** | `ClosestTargetStrategy`, `StrongestTargetStrategy`, `LowestHpTargetStrategy` | Players toggle defender targeting priority at runtime (e.g., switch to `Strongest` on Wave 10 Boss). |
| **Factory Method Pattern (GoF)** | `abstract class HeroFactory` → `ArcherHeroFactory`, `MageHeroFactory`, `LightningHeroFactory`, `FrostHeroFactory` | Eliminates `switch-case` object creation; each `HeroCardData` holds its concrete `HeroFactory` creator. |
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
    HeroFactory <|-- ArcherHeroFactory
    HeroFactory <|-- MageHeroFactory
    HeroFactory <|-- LightningHeroFactory
    HeroFactory <|-- FrostHeroFactory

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
    DefenderBase <|-- HeroBase
    IDamageable <|.. HeroBase
    HeroBase <|-- ArcherHero
    HeroBase <|-- MageHero
    HeroBase <|-- LightningHero
    HeroBase <|-- FrostHero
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
