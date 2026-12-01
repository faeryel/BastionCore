# Bastion Core — Endless Wave Tower Defense (Unity 6 · 2D Pixel Art)

> **Data Structures & Object-Oriented Programming for Games (GI161)**  
> **Game Jam:** [Data Structures for Game 2026 (itch.io)](https://itch.io/jam/data-structures-for-game-2026)

**Bastion Core** is a 2D pixel-art endless wave tower defense game set in an atmospheric Dark Fantasy **Forest Clearing**. Defend the central **Monolith Core** against 360° waves of forest monsters (**Forest Goblins**, **Dire Shadow Wolves**, **Corrupted Moss Treants**, and the **Fallen Forest Monarch Boss** every 10 waves). Deploy random **Hero Cards** anywhere on the battlefield across **7 distinct Hero classes**, time **4 Tactical Gadgets** (`[Q]` Bomb, `[W]` Frost, `[E]` Stun, `[T]` Taunt Beacon) purchasable every wave to protect the Monolith, upgrade entire **Hero Classes** at once, and draft **1 of 3 random Expedition Perks every 5 waves**.

---

## Core OOP & Data Structures Architecture (GI161)

| Concept / Data Structure | Implementation in Bastion Core | Gameplay Role |
| :--- | :--- | :--- |
| **Abstraction & Inheritance** | `DefenderBase` → `MainTower`, `HeroBase` → **7 Classes** (`PaladinHero`, `FrostHero`, `ArcherHero`, `MageHero`, `LightningHero`, `HealerHero`, `EngineerHero`)<br>`EnemyBase` → `GruntEnemy`, `RunnerEnemy`, `TankEnemy`, `BossEnemy`<br>`TacticalGadget` → `BombGadget`, `FrostGadget`, `StunGadget`, `TauntGadget` | Shared targeting, cooldown, health, and upgrade logic across 7 Hero classes, 4 Enemy classes, and 4 Tactical Gadgets. |
| **Polymorphism & Command Pattern** | `PerformAttack(EnemyBase)`, `TryPerformSupportAction()`, `UpdateMovement(float)`, `MoveBehavior(float)`, `TakeDamage(float)`, `TacticalGadget.Execute(...)` | Distinct combat & support behaviors: Melee Cleave + Knockback (`PaladinHero`), Ice Cleave + Slow (`FrostHero`), Arrow/Fireball/Chain Lightning, Hero-only Healing (`HealerHero`), Monolith-only Repair (`EngineerHero`), and 4 active battlefield Gadgets. |
| **Interface Segregation & Multiple Interfaces** | `IDamageable` (`MainTower`, `HeroBase`, `EnemyBase`, `TauntBeacon`), `IHealable` (`MainTower`, `HeroBase`), `IUpgradeable` (`DefenderBase`, `HeroClassUpgrade`), `ITargetingStrategy` | Clean separation of contracts: `HealerHero` heals `HeroBase` (`IHealable`), `EngineerHero` repairs `MainTower` (`IHealable`), and `TauntBeacon` (`IDamageable`) pulls monster aggro away from the Monolith. |
| **Class-Wide Upgrade Architecture** | `HeroClassUpgradeManager` (`Dictionary<HeroClassType, HeroClassUpgrade>`) + `event Action<HeroClassType, int> OnClassUpgraded` | Upgrading a Hero Class strengthens **all deployed AND future Heroes** of that class simultaneously. |
| **Factory Method Pattern (GoF)** | `abstract class HeroFactory` → 7 Concrete Factories (`PaladinHeroFactory`, `FrostHeroFactory`, `ArcherHeroFactory`, `MageHeroFactory`, `LightningHeroFactory`, `HealerHeroFactory`, `EngineerHeroFactory`) | Eliminates `switch-case` Hero creation; each `HeroCardData` holds its concrete `HeroFactory`. |
| **Strategy Pattern** | `ITargetingStrategy` → `ClosestTargetStrategy`, `StrongestTargetStrategy`, `LowestHpTargetStrategy` | Players switch targeting priorities live per unit during combat. |
| **Delegates & Events (Observer)** | `event Action<...>` in `EconomyManager`, `WaveManager`, `GameManager`, `MainTower`, `HeroClassUpgradeManager`, `TacticalGadgetManager`; `Action<GameManager>` in `UpgradeCardData` | Fully decouples gameplay systems from `BastionUIController` (press `[F1]` in-game to inspect live OOP/DS telemetry!). |
| **Data Structure: `Queue<T>`** | `WaveManager` (`Queue<EnemySpawnEntry>`) | FIFO wave scheduling for progressive enemy spawning and Wave 10/20/30 Boss entrances. |
| **Data Structure: `Dictionary<K, Queue<V>>`** | `ObjectPoolManager` | O(1) Object Pooling for enemies, projectiles, lightning beams, AoE rings, melee slashes, and floating popups for smooth WebGL performance. |
| **Data Structure: `Dictionary<Enum, T>`** | `MainTower` (`Dictionary<TowerStatType, TowerUpgradeStat>`), `HeroClassUpgradeManager` (`Dictionary<HeroClassType, HeroClassUpgrade>`), `TacticalGadgetManager` (`Dictionary<GadgetType, TacticalGadget>`) | O(1) lookup for 4-stat Monolith upgrades, 7-Class Hero upgrades, and 4 Tactical Gadget inventories. |
| **Data Structure: `List<T>` + Fisher-Yates Shuffle** | `HeroCardDeck` & `UpgradeCardDeck` | Unbiased random draws for live Hero Cards and every-5-wave 3-Card Expedition Perk drafts. |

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

    class HeroClassUpgrade {
        +HeroClassType HeroType
        +int Level
        +TryUpgrade() bool
    }
    IUpgradeable <|.. HeroClassUpgrade

    class HeroClassUpgradeManager {
        -Dictionary~HeroClassType, HeroClassUpgrade~ upgrades
        +event Action~HeroClassType, int~ OnClassUpgraded
        +GetClassUpgrade(HeroClassType type) HeroClassUpgrade
    }
    HeroClassUpgradeManager --> HeroClassUpgrade

    class TacticalGadget {
        <<abstract>>
        +GadgetType Kind
        +int Charges
        +TryPurchase(EconomyManager) bool
        #Execute(...)*
    }
    TacticalGadget <|-- BombGadget
    TacticalGadget <|-- FrostGadget
    TacticalGadget <|-- StunGadget
    TacticalGadget <|-- TauntGadget

    class TauntBeacon {
        +float TauntRadius
        +TakeDamage(float amount)
    }
    IDamageable <|.. TauntBeacon
    TauntGadget ..> TauntBeacon : spawns

    class TacticalGadgetManager {
        -Dictionary~GadgetType, TacticalGadget~ gadgets
        +TryBuyGadget(GadgetType, EconomyManager) bool
        +TryUseGadget(GadgetType, Vector3, ...) bool
    }
    TacticalGadgetManager --> TacticalGadget

    class HeroFactory {
        <<abstract>>
        +CreateCardData()* HeroCardData
        #AddConcreteHeroComponent(GameObject go)* HeroBase
        +SpawnHero(...) HeroBase
    }
    HeroFactory <|-- PaladinHeroFactory
    HeroFactory <|-- FrostHeroFactory
    HeroFactory <|-- ArcherHeroFactory
    HeroFactory <|-- MageHeroFactory
    HeroFactory <|-- LightningHeroFactory
    HeroFactory <|-- HealerHeroFactory
    HeroFactory <|-- EngineerHeroFactory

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
    HeroBase <|-- FrostHero
    HeroBase <|-- ArcherHero
    HeroBase <|-- MageHero
    HeroBase <|-- LightningHero
    HeroBase <|-- HealerHero
    HeroBase <|-- EngineerHero
    HealerHero ..> IHealable : heals Heroes
    EngineerHero ..> IHealable : repairs Monolith
    HeroFactory ..> HeroBase : creates

    class EnemyBase {
        <<abstract>>
        #float currentHealth
        #float maxHealth
        +TakeDamage(float amount)
        +ApplySlow(float factor, float duration)
        +ApplyStun(float duration)
        #MoveBehavior(float dt, Vector3 targetPos)
    }
    IDamageable <|.. EnemyBase
    EnemyBase <|-- GruntEnemy
    EnemyBase <|-- RunnerEnemy
    EnemyBase <|-- TankEnemy
    EnemyBase <|-- BossEnemy

    GameManager --> WaveManager
    GameManager --> EconomyManager
    GameManager --> MainTower
    GameManager --> HeroClassUpgradeManager
    GameManager --> TacticalGadgetManager
    GameManager --> HeroCardDeck
    GameManager --> UpgradeCardDeck
    WaveManager --> ObjectPoolManager
```

---

## Project Structure

```text
Assets/
├── Resources/Sprites/  (Hand-crafted Pixel Art Hero sprites + Forest Clearing BG)
├── Scenes/
│   └── BastionCore.unity
└── Scripts/
    ├── Core/         (BastionPalette, GameState, GameManager, EconomyManager, ObjectPoolManager, ProceduralAudioManager)
    ├── Interfaces/   (IDamageable, IHealable, IUpgradeable, ITargetingStrategy)
    ├── Strategies/   (ClosestTargetStrategy, StrongestTargetStrategy, LowestHpTargetStrategy)
    ├── Factories/    (HeroFactory + 7 Concrete Hero Factories)
    ├── Combat/       (DefenderBase, MainTower, HeroBase, HeroSubclasses, HeroClassUpgradeManager, TacticalGadgetSystem, HeroCardDeck, UpgradeCardDeck, Projectile)
    ├── Enemies/      (EnemyBase, EnemySubclasses, EnemyTypes, WaveManager)
    ├── Visuals/      (ProceduralSpriteFactory, ArenaRenderer, FloatingTextManager, CameraFeedback)
    └── UI/           (UIHelper, BastionUIController, GameBootstrapper)
```

## Built With
- **Engine:** Unity `6000.3.8f1` (2D URP + `PixelPerfectCamera` + WebGL)
- **Language:** C# (.NET)
