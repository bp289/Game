using UnityEngine;

/// <summary>Builds a character and injects the movement implementation chosen by <see cref="CreateMovement"/>.</summary>
public class CharacterFactory
{
    readonly WeaponFactory weapons;

    public CharacterFactory() : this(new WeaponFactory()) { }

    public CharacterFactory(WeaponFactory weapons)
    {
        this.weapons=weapons ?? throw new System.ArgumentNullException(nameof(weapons));
    }

    /// <summary>Connects the scene’s controller and camera to a new character using the supplied tuning values.</summary>
    public Character Create(CharacterController body, Camera view, MovementSettings settings)
    {
        return new Character(CreateMovement(body, view, settings), weapons.Create());
    }

    /// <summary>Creates the default parkour behaviour. Override this factory method to supply another <see cref="IMovement"/>.</summary>
    protected virtual IMovement CreateMovement(CharacterController body, Camera view, MovementSettings settings)
    {
        return new ParkourMovement(body, view, settings);
    }
}
