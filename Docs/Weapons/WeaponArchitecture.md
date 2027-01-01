# Weapon architecture

[Event publishers and subscribers](WeaponEvents.md)

`Runner` uses `CharacterFactory.Create()` to build a character. The factory calls `WeaponFactory.Create()` for a fresh loadout. The character and the player’s combat components share one inventory.

## Character and weapon state

```text
Character
├── IMovement
│   └── IMovementStatus
└── WeaponInventory
    ├── Weapons                         Ordered list of owned weapons
    └── EquippedWeapon                  Selected Weapon, or null
        ├── WeaponData                  Shared settings and sounds
        ├── IWeaponManager              Firing, cooldowns and reloads
        │   ├── WeaponAmmo              Ready rounds and optional reserve
        │   └── DefaultWeaponManager
        │       └── ShotgunWeaponManager
        ├── IFireBehaviour
        │   ├── HitscanFireBehaviour
        │   └── ProjectileFireBehaviour
        └── Status (IWeaponObservable)
            ├── IWeaponStatus           Read-only state
            └── IWeaponEvents           Synchronous notifications
```

[WeaponInventory](../../Assets/Combat/Weapons/WeaponInventory.cs) adds and removes weapons, switches between them, and routes pickups to the equipped weapon. Adding the first weapon equips it. Removing the equipped weapon selects the next one, wrapping to the first if needed.

[WeaponFactory](../../Assets/Combat/Weapons/WeaponFactory.cs) creates each weapon from a [WeaponData](../../Assets/Combat/Weapons/WeaponData.cs) asset. [RevolverData](../../Assets/Combat/Weapons/RevolverData.cs) and [ShotgunData](../../Assets/Combat/Weapons/ShotgunData.cs) choose the firing behaviour and model. Weapons can share an asset while keeping separate ammo counts and timers.

| Weapon | Manager | Fire behaviour | Animated model | Weapon camera |
| --- | --- | --- | --- | --- |
| [Revolver](../../Assets/Resources/Weapons/Revolver.asset) | `DefaultWeaponManager` | `HitscanFireBehaviour` | `PistolView` | 60° |
| [Shotgun](../../Assets/Resources/Weapons/Shotgun.asset) | `ShotgunWeaponManager` | `ProjectileFireBehaviour` | `ShotgunView` | 40° |

Weapons use a single ammo pool by default. The revolver starts with 12 rounds, carries up to 24 and gets six per pickup. Only `ShotgunData` enables `UsesReload`. The shotgun keeps spare shells in reserve and waits for the draw and recoil to finish before reloading. Both weapons use the same world camera, which rests at 105°.

The manager records the start time and deadline of each shot using the current Fire Delay. The view samples the full Fire clip using `IWeaponStatus.FireProgress(now)`. A new delay applies to the next shot, so a timing change cannot cut the current animation short.

## Input, gameplay and presentation

```text
PlayerCombat                            Connects the player's input, simulation and presentation
├── PlayerWeapons                       Reads input and issues commands
│   ├── WeaponInventory                 Selects the equipped weapon
│   └── EquippedWeapon                  Receives trigger, reload and tick commands
├── ShotContext                         Shooter, aim, collision mask and launch callback
├── ProjectileSimulation                Advances rounds independently of selection
├── ShotEvents                          Reports results for this shooter
└── WeaponPresentation                  Rebinds observers when selection changes
    ├── WeaponHud                       Ammo, reload progress and confirmed hit markers
    ├── WeaponEffects                   Muzzle tracers, moving trails and impacts
    ├── WeaponAudio                     Shot, pickup and timed reload sounds
    └── WeaponView (IWeaponView)
        ├── Weapon camera               Renders the held model
        ├── WeaponMotion                Sway, stride and landing response
        ├── WeaponLayouts               Offset, size and yaw by weapon asset
        └── AnimatedWeapon
            ├── PistolView
            └── ShotgunView
```

## How a shot reaches the world

```text
PlayerWeapons.Tick()
    └── Weapon.Tick()
        ├── IWeaponManager.Tick()       Checks timing and ammo, publishes events
        └── IFireBehaviour.Fire()       Runs only for an approved shot
            ├── HitscanFireBehaviour.Fire()
            │   └── ShotTrace.TryHit()  Checks the whole ray immediately
            └── ProjectileFireBehaviour.Fire()
                └── ProjectileSimulation.Launch() for each round
                    └── Projectile.Tick() on subsequent frames
                        └── ShotTrace.TryHit() over the distance travelled
```

[PlayerCombat](../../Assets/Combat/PlayerCombat.cs) passes the current camera aim to [PlayerWeapons](../../Assets/Combat/PlayerWeapons.cs) in a [ShotContext](../../Assets/Combat/Weapons/ShotContext.cs). Each [Weapon](../../Assets/Combat/Weapons/Weapon.cs) calls its own [fire behaviour](../../Assets/Combat/Weapons/FireBehaviour.cs) when its manager approves a shot.

- The revolver resolves a ray from the camera immediately. A miss ends at maximum range.
- The shotgun sends one round down the crosshair and spreads the rest over a disc. Each [Projectile](../../Assets/Combat/Weapons/Projectile.cs) retains the origin, direction and data of the shot that spawned it. [ProjectileSimulation](../../Assets/Combat/Weapons/ProjectileSimulation.cs) advances active rounds on the player even after a weapon switch or removal.
- [ShotTrace](../../Assets/Combat/Weapons/ShotTrace.cs) finds the nearest blocking collider, skips the shooter and ignores triggers without an `IShotTarget`. A solid wall stops the shot. A damageable collider receives `IShotTarget.TakeHit()` directly.
- [WeaponEffects](../../Assets/Combat/Weapons/Presentation/WeaponEffects.cs) draws tracers from the muzzle and flashes at impacts. The HUD shows a hit marker only when a target accepts damage. Both listen to the shooter’s events across weapon changes.

## Optional practice range

```text
Practice yard (scene object)
└── PracticeRange
    ├── PracticeTarget (IShotTarget)    Plate health, recoil and respawning
    ├── Ammo crates                     Pickup checks and restocking
    └── Plate counter                   Number of broken targets
```

Both existing scenes attach [PracticeRange](../../Assets/Levels/PracticeRange/PracticeRange.cs) to **Practice yard**. Disabling that component hides the range props and counter. Other levels can leave it out and use their own `IShotTarget` implementations.

In `Update`, the player selects a weapon before the range checks nearby crates. A successful pickup calls `WeaponInventory.CollectAmmo()` for the selected weapon. In `LateUpdate`, the player processes firing and reloads. The range keeps its own score and respawn timers when the player’s combat component is disabled.
