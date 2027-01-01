# Weapon events

[Weapon architecture](WeaponArchitecture.md)

Read each row from left to right. The publisher updates state, raises the event and calls its subscribers synchronously on Unity’s main thread. Rows marked **Editor only** have no runtime listener.

## Inventory events

[WeaponInventory](../../Assets/Combat/Weapons/WeaponInventory.cs) publishes these events for one character.

| Publisher method | Event | Subscriber method | When it fires |
| --- | --- | --- | --- |
| `AddWeapon(weapon, now)` | `WeaponAdded` | **Editor only** · `WeaponChecks.CheckInventory()` | A weapon joins the inventory. |
| `RemoveWeapon(weapon, now)` | `WeaponRemoved` | **Editor only** · `WeaponChecks.CheckInventory()` | A weapon leaves the inventory. |
| `Select(next, now)` | `EquippedWeaponChanged` | `WeaponPresentation.OnWeaponChanged(previous, current)` | The new selection is ready, including an empty selection. |

The first addition or removal of the equipped weapon can change selection. In those cases, `EquippedWeaponChanged` fires before `WeaponAdded` or `WeaponRemoved`. Selecting the current weapon again emits nothing.

## Per-weapon events

[DefaultWeaponManager](../../Assets/Combat/Weapons/WeaponManager.cs) publishes the following events. `ShotgunWeaponManager` inherits these publishers. Only the shotgun emits reload events. Listeners subscribe through the equipped weapon’s `Status` property.

| Publisher method | Event | Subscriber methods | When it fires |
| --- | --- | --- | --- |
| `Tick()` or `Collect()` | `AmmoChanged` | `WeaponHud.RefreshAmmo()` | A shot, refill or pickup changes the counts. |
| `Tick()` | `Fired` | `WeaponView.Recoil()`, `WeaponAudio.OnFired()` | The manager spends a round and sets the cooldown. |
| `Tick()` | `DryFired` | **Editor only** · `WeaponChecks.CheckRevolver()` | The player tries to fire an empty weapon with no reserve. |
| `Collect()` | `AmmoCollected` | `WeaponHud.OnAmmoCollected()`, `WeaponAudio.OnAmmoCollected()` | A pickup adds ready rounds to the revolver or spare shells to the shotgun. |
| `Reload(now)` | `ReloadStarted` | `WeaponAudio.OnReloadStarted()` | The reload timer starts, including after a queued reload. |
| `Tick()` | `ReloadCompleted` | `WeaponAudio.ClearCue()` | The manager refills the magazine and clears the timer. |
| `CancelAction()` | `ReloadCancelled` | `WeaponAudio.ClearCue()` | An active reload stops without spending reserve ammo. |

## Shot feedback

[ShotEvents](../../Assets/Combat/Weapons/ShotContext.cs) belongs to the shooter. [WeaponPresentation](../../Assets/Combat/Weapons/Presentation/WeaponPresentation.cs) keeps the [effects](../../Assets/Combat/Weapons/Presentation/WeaponEffects.cs) and HUD listeners attached across weapon switches, so a delayed impact still reaches the original shooter.

| Calling method | Publisher method | Event | Subscriber method |
| --- | --- | --- | --- |
| `HitscanFireBehaviour.Fire()` | `ShotEvents.Resolve()` | `ShotResolved` | `WeaponEffects.DrawBeam()` |
| `ProjectileFireBehaviour.Fire()` | `ShotEvents.ReportLaunch()` | `ProjectileLaunched` | `WeaponEffects.StartTrail()` |
| `ShotTrace.ApplyHit()` | `ShotEvents.ReportImpact()` | `ImpactOccurred` | `WeaponEffects.DrawImpact()` |
| `ShotTrace.ApplyHit()` | `ShotEvents.ReportImpact()` | `DamageDealt` | `WeaponHud.OnDamageDealt()` |

An impact on a wall produces a flash. Only a successful `IShotTarget.TakeHit()` also triggers `DamageDealt`. The HUD keeps the hit marker visible for 0.105 seconds. Reaching maximum range without a collision produces neither event.

## Event order

```text
Shot             AmmoChanged → Fired
Empty shotgun    ReloadStarted once recoil finishes, if reserve ammo is available
Pickup           AmmoChanged → AmmoCollected
Refill           AmmoChanged → ReloadCompleted
Weapon switch    ReloadCancelled if reloading → EquippedWeaponChanged
Hitscan          Optional impact events → ShotResolved
Projectile       ProjectileLaunched → later impact events or expiry
Impact           ImpactOccurred → DamageDealt if the target accepted damage
```

[WeaponHud](../../Assets/Combat/Weapons/Presentation/WeaponHud.cs) refreshes both ammo labels before the command returns. Unity draws the updated values at the next IMGUI repaint. The HUD and [WeaponView](../../Assets/Combat/Weapons/Presentation/WeaponView.cs) read reload progress directly from `IWeaponStatus`.

## Switching observers

```text
WeaponInventory.Select()
└── EquippedWeaponChanged(previous, current)
    └── WeaponPresentation.OnWeaponChanged(previous, current)
        ├── WeaponHud.Observe(current?.Status)
        ├── WeaponView.Observe(current?.Status)
        └── WeaponAudio.Observe(current?.Status)
```

[WeaponPresentation](../../Assets/Combat/Weapons/Presentation/WeaponPresentation.cs) also binds the initial selection when enabled. Each observer detaches from the previous weapon before reading the new state. An empty selection clears the observers. Disabling `PlayerCombat` releases the subscriptions.

A nested change to inventory membership or selection during a weapon command or another inventory change returns `false`. [WeaponChecks](../../Assets/Combat/Weapons/Editor/WeaponChecks.cs) covers this guard and the event order.
