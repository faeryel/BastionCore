# Bastion Core

2D Endless Wave Tower Defense made with Unity 6 (URP / WebGL) for **GI161 (Data Structures & OOP for Games)**, **GI241 (HCI/UX)**, and the [Data Structures for Game 2026 Jam](https://itch.io/jam/data-structures-for-game-2026) on itch.io.

## About the Game

Defend the central **Monolith Core** from 360° waves of monsters in a dark-fantasy forest sanctuary. The Monolith itself cannot attack—your survival depends on deploying and positioning **Heroes** around it, triggering proximity **Synergy Combos**, fortifying the Monolith's HP/Armor/Regen, and timing **Tactical Gadgets** between waves.

### Features
- **7 Hero Classes (max 2 per class, 10 total squad):**
  - **Lumiere Vanguard** — Frontline melee tank with AoE cleave & knockback
  - **Monolith Frostblade** — Ice melee fighter that slows enemies
  - **Lumina Marksman** — Long-range single-target DPS
  - **Chroma Painter** — Fireball AoE splash damage
  - **Clairvoyant Arcanist** — Chain lightning bouncing across enemies
  - **Lumina Mender** — Heals injured allies on the battlefield
  - **Monolith Artisan** — Repairs and maintains the central Monolith Core
- **Proximity Synergy Combos:** Place compatible Heroes near each other (`2.65m`) to trigger **Chroma Burn**, **Frost Shatter**, or **Bastion Bulwark**.
- **4 Tactical Gadgets:** Bomb `[Q]`, Frost Nova `[W]`, Stun Pulse `[E]`, and Taunt Beacon `[T]`.
- **14 Perks:** Draft 1 of 3 random Perks every 5 waves; Boss wave every 10 waves.
- **Class-Wide Upgrades & Hero Selling:** Upgrading a class strengthens all deployed and future units of that class. Sell Heroes anytime for a 70% Gold refund.

## Controls

| Key | Action |
| :--- | :--- |
| `1` – `4` | Select Hero Card to deploy (Left-Click on arena to place) |
| `Q` / `W` / `E` / `T` | Arm Tactical Gadget (Bomb / Frost / Stun / Taunt) |
| `R` | Reroll Hero Cards (`15g`) |
| `F` | Toggle game speed (`1x` / `2x`) |
| `Space` | Skip prep countdown / Start next wave |
| `H` | Open How to Play guide |
| `P` / `Esc` | Pause menu |
| `F1` | Toggle OOP & Data Structures live telemetry |

## OOP & Data Structures (GI161)

- **Inheritance & Polymorphism:** `DefenderBase` → `MainTower` & `HeroBase` (7 subclasses), `EnemyBase` (4 subclasses), `TacticalGadget` (4 subclasses).
- **Interfaces:** `IDamageable`, `IHealable`, `IUpgradeable`, `ITargetingStrategy`.
- **Design Patterns:**
  - **Factory Method:** `HeroFactory` + 7 concrete factories for spawning Heroes without switch-cases.
  - **Strategy Pattern:** `ClosestTargetStrategy`, `StrongestTargetStrategy`, `LowestHpTargetStrategy` (switchable per Hero during combat).
  - **Observer (Events):** C# `event Action<...>` decouples gameplay systems from `BastionUIController`.
- **Data Structures:**
  - `Queue<EnemySpawnEntry>` in `WaveManager` for FIFO wave spawning.
  - `Dictionary<string, Queue<GameObject>>` in `ObjectPoolManager` for O(1) object pooling.
  - `Dictionary<Enum, T>` for Monolith upgrades, Hero class upgrades, and Gadget inventory.
  - `List<T>` + Fisher-Yates shuffle in `HeroCardDeck` and `UpgradeCardDeck`.

## Class Diagram

```mermaid
classDiagram
    direction TB

    class IDamageable {
        <<interface>>
        +TakeDamage(float amount)
    }
    class IHealable {
        <<interface>>
        +Heal(float amount)
    }
    class IUpgradeable {
        <<interface>>
        +TryUpgrade() bool
    }
    class ITargetingStrategy {
        <<interface>>
        +SelectTarget(...) EnemyBase
    }

    ITargetingStrategy <|.. ClosestTargetStrategy
    ITargetingStrategy <|.. StrongestTargetStrategy
    ITargetingStrategy <|.. LowestHpTargetStrategy

    DefenderBase ..|> IUpgradeable
    DefenderBase --> ITargetingStrategy
    DefenderBase <|-- MainTower
    MainTower ..|> IDamageable
    MainTower ..|> IHealable
    DefenderBase <|-- HeroBase
    HeroBase ..|> IDamageable
    HeroBase ..|> IHealable
    HeroBase <|-- PaladinHero
    HeroBase <|-- FrostHero
    HeroBase <|-- ArcherHero
    HeroBase <|-- MageHero
    HeroBase <|-- LightningHero
    HeroBase <|-- HealerHero
    HeroBase <|-- EngineerHero

    HeroFactory <|-- PaladinHeroFactory
    HeroFactory <|-- FrostHeroFactory
    HeroFactory <|-- ArcherHeroFactory
    HeroFactory <|-- MageHeroFactory
    HeroFactory <|-- LightningHeroFactory
    HeroFactory <|-- HealerHeroFactory
    HeroFactory <|-- EngineerHeroFactory
    HeroFactory ..> HeroBase : spawns

    EnemyBase ..|> IDamageable
    EnemyBase <|-- GruntEnemy
    EnemyBase <|-- RunnerEnemy
    EnemyBase <|-- TankEnemy
    EnemyBase <|-- BossEnemy

    TacticalGadget <|-- BombGadget
    TacticalGadget <|-- FrostGadget
    TacticalGadget <|-- StunGadget
    TacticalGadget <|-- TauntGadget

    GameManager --> WaveManager
    GameManager --> EconomyManager
    GameManager --> MainTower
    GameManager --> HeroClassUpgradeManager
    GameManager --> TacticalGadgetManager
    WaveManager --> ObjectPoolManager
```

## Folder Structure

```text
Assets/
├── Resources/
│   ├── Sprites/      # Arena background, Hero & Enemy sprites, VFX
│   └── UI/           # Game logo and UI assets
├── Scenes/
│   └── BastionCore.unity
└── Scripts/
    ├── Core/         # GameManager, EconomyManager, ObjectPoolManager, Audio
    ├── Interfaces/   # IDamageable, IHealable, IUpgradeable, ITargetingStrategy
    ├── Strategies/   # Closest, Strongest, Lowest HP targeting
    ├── Factories/    # HeroFactory + 7 Hero factories
    ├── Combat/       # MainTower, HeroBase, HeroSubclasses, Upgrades, Gadgets, Decks
    ├── Enemies/      # EnemyBase, EnemySubclasses, WaveManager
    ├── Visuals/      # ProceduralSpriteFactory, ArenaRenderer, FloatingText, CameraFeedback
    └── UI/           # UIHelper, BastionUIController, GameBootstrapper
```

## Tech Stack
- Unity `6000.3.8f1` (2D URP + WebGL)
- C# (.NET)
