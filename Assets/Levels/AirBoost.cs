using UnityEngine;

/// <summary>Launches a player through an opening toward an upper landing.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(Collider))]
public sealed class AirBoost : MonoBehaviour
{
    [Tooltip("Place this marker on the surface where the player should land.")]
    public Transform landing;
    [Min(.5f), Tooltip("Height of the player's feet above the landing at the top of the arc.")]
    public float clearance = 5f;

    void OnTriggerEnter(Collider other)
    {
        if (landing && other.TryGetComponent<Runner>(out var player))
            player.Launch(landing.position, clearance);
    }
}
