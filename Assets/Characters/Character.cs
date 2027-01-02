using UnityEngine;

/// <summary>Coordinates respawning and delegates motion to an injected <see cref="IMovement"/>.</summary>
public sealed class Character
{
    readonly IMovement movement;
    public WeaponInventory Weapons { get; }
    /// <summary>Exposes the same movement instance through its read-only status interface.</summary>
    public IMovementStatus Status => movement;
    public MovementSettings MovementSettings
    {
        get => movement.Settings;
        set => movement.Settings = value;
    }

    /// <summary>Creates a character with the supplied movement behaviour.</summary>
    /// <exception cref="System.ArgumentNullException">The movement dependency is null.</exception>
    public Character(IMovement movement, WeaponInventory weapons)
    {
        Weapons = weapons ?? throw new System.ArgumentNullException(nameof(weapons));
        this.movement = movement ?? throw new System.ArgumentNullException(nameof(movement));
    }

    /// <summary>Respawns on reset or below Y = -10, then processes this frame’s input.</summary>
    public void Tick(PlayerInput input, float dt)
    {
        if (input.Reset || movement.Height < -10f)
            movement.Respawn();

        movement.Tick(input, dt);
    }

    public void AddImpulse(Vector3 impulse) => movement.AddImpulse(impulse);
    public void Launch(Vector3 landing, float clearance) => movement.Launch(landing, clearance);

    /// <summary>Forwards the surface normal to the active movement implementation.</summary>
    public void OnContact(Vector3 normal) => movement.OnContact(normal);
}
