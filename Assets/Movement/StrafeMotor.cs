using UnityEngine;

/// <summary>Applies ground friction and accelerates along the requested direction only.</summary>
public static class StrafeMotor
{
    /// <summary>Advances horizontal velocity. Opposite input adds braking to ground friction.</summary>
    /// <param name="velocity">Current horizontal velocity in metres per second.</param>
    /// <param name="wish">Unit input direction in world space, or zero with no input.</param>
    /// <param name="grounded">Whether to apply ground friction and the running speed limit.</param>
    /// <param name="settings">Acceleration and friction tuning supplied by the character factory.</param>
    /// <param name="dt">Elapsed simulation time in seconds.</param>
    /// <param name="slideCarry">Reduce landing friction after a slide jump unless the player actively brakes.</param>
    public static Vector3 Step(Vector3 velocity, Vector3 wish, bool grounded, MovementSettings settings, float dt, bool slideCarry = false)
    {
        // Short steps keep the stopping time consistent across rendering frame rates.
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 128f));
        float time = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            if (grounded)
            {
                float speed = velocity.magnitude;
                if (speed > 0f)
                {
                    bool coasting = slideCarry && speed > settings.speed && Vector3.Dot(velocity, wish) >= 0f;
                    float friction = coasting ? settings.friction * .08f : settings.friction;
                    float drop = Mathf.Max(speed, settings.stopSpeed) * friction * time;
                    velocity *= Mathf.Max(0f, speed - drop) / speed;
                }
            }

            // Limit the component along input so turning preserves sideways momentum.
            float projected = Vector3.Dot(velocity, wish);
            float limit = grounded ? settings.speed : settings.airWishSpeed;
            // Brake opposing momentum quickly, then use gentler acceleration for strafe jumps.
            float gain = settings.groundAcceleration * time;
            if (!grounded)
            {
                float brake = Mathf.Min(Mathf.Max(0f, -projected), settings.counterAcceleration * time);
                float remaining = time - brake / Mathf.Max(.001f, settings.counterAcceleration);
                gain = brake + settings.airAcceleration * remaining;
            }
            gain = Mathf.Clamp(limit - projected, 0f, Mathf.Max(0f, gain));
            velocity += wish * gain;
        }
        return Vector3.ClampMagnitude(velocity, settings.dashSpeed);
    }
}
