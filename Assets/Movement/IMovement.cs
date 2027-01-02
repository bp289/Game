using UnityEngine;

/// <summary>Post-collision velocity in player space and camera turn in degrees this frame.</summary>
public struct Locomotion
{
    public Vector3 LocalVelocity;
    public Vector2 LookDelta;
    public bool Grounded, Sliding, Dashing;
}

/// <summary>Read-only movement data for the HUD. Consumers can inspect these values without controlling the character.</summary>
public interface IMovementStatus
{
    Locomotion Motion { get; }
    /// <summary>Horizontal speed in metres per second, excluding jumps and falls.</summary>
    float Speed { get; }
    /// <summary>Dash cooldown progress from zero to one. An air dash also requires stamina.</summary>
    float DashReadyFraction { get; }
    /// <summary>Current stamina in points, including any partially recharged point.</summary>
    float Stamina { get; }
    /// <summary>Maximum number of stamina points.</summary>
    int Capacity { get; }
}

/// <summary>Defines how <see cref="Character"/> drives movement. The factory supplies an implementation, such as <see cref="ParkourMovement"/>, through the character constructor.</summary>
public interface IMovement : IMovementStatus
{
    /// <summary>Live tuning for this character. Changing it preserves movement in progress.</summary>
    MovementSettings Settings { get; set; }
    /// <summary>World-space Y position used to detect falls below the level.</summary>
    float Height { get; }
    /// <summary>Advances movement by one frame.</summary>
    /// <param name="input">Movement and look commands captured for this frame.</param>
    /// <param name="dt">Simulation time to advance, in seconds.</param>
    void Tick(PlayerInput input, float dt);
    /// <summary>Returns to the spawn point and resets movement state and stamina.</summary>
    void Respawn();
    void AddImpulse(Vector3 impulse);
    /// <summary>Launch to a landing point with a specified height above it.</summary>
    void Launch(Vector3 landing, float clearance);
    /// <summary>Responds to a collision reported by the character controller.</summary>
    /// <param name="normal">World-space surface normal pointing away from the obstacle.</param>
    void OnContact(Vector3 normal);
}

/// <summary>Per-character movement tuning, initially taken from the scene's Runner.</summary>
public struct MovementSettings
{
    public const float MinFov=45, MaxFov=160;
    /// <summary>Vertical field of view in degrees before the dash boost.</summary>
    public float fieldOfView;
    /// <summary>Run speed, launch speed, downward acceleration, dash speed and mouse sensitivity.</summary>
    public float speed, jumpSpeed, gravity, dashSpeed, sensitivity;
    /// <summary>Seconds to recover one point, air braking acceleration and wall jump push-off speed.</summary>
    public float secondsPerPoint, counterAcceleration, wallPush;
    /// <summary>Acceleration along the desired direction after cancelling opposing momentum.</summary>
    public float airAcceleration;
    /// <summary>Ground acceleration in metres per second squared.</summary>
    public float groundAcceleration;
    /// <summary>Ground speed loss coefficient per second and minimum speed used to compute friction.</summary>
    public float friction, stopSpeed;
    /// <summary>Air acceleration stops adding speed when velocity along input reaches this value.</summary>
    public float airWishSpeed;
    /// <summary>Maximum stamina, in whole points.</summary>
    public int capacity;
}
