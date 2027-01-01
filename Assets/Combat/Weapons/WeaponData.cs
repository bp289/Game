using UnityEngine;

/// <summary>Shared asset. Each call to the factory creates fresh runtime state.</summary>
public abstract class WeaponData : ScriptableObject
{
    [SerializeField] string displayName;
    [SerializeField, Min(1)] int capacity=6;
    [SerializeField, Min(0)] int reserveLimit=18;
    [Tooltip("Seconds between shots. The complete Fire animation plays over this interval.")]
    [SerializeField, Min(0)] float fireDelay=46f/60f;
    [SerializeField, Min(.001f)] float reloadTime=1.15f;
    [SerializeField, Min(0)] float drawTime;
    [SerializeField, Min(0)] float damage=50f;
    [SerializeField, Min(.01f)] float range=160f;
    [Header("Shot effects")]
    [SerializeField, Min(0)] float tracerWidth=.022f;
    [SerializeField, Min(0)] float impactSize=.23f;
    [SerializeField, Min(0)] float impactDuration=.075f;
    [Header("Sounds")]
    [SerializeField] AudioClip shotSound, reloadSound;
    [SerializeField, Range(0,1)] float shotVolume=.46f;
    [SerializeField, Range(0,1)] float reloadCue;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public int Capacity => capacity;
    public int ReserveLimit => reserveLimit;
    public virtual bool UsesReload => false;
    public float FireDelay => fireDelay;
    public float ReloadTime => reloadTime;
    public float DrawTime => drawTime;
    public float Damage => damage;
    public float Range => range;
    public float TracerWidth => tracerWidth;
    public float ImpactSize => impactSize;
    public float ImpactDuration => impactDuration;
    public AudioClip ShotSound => shotSound;
    public float ShotVolume => shotVolume;
    public AudioClip ReloadSound => reloadSound;
    public float ReloadCue => reloadCue;

    public virtual IWeaponManager CreateManager(WeaponAmmo ammo) => new DefaultWeaponManager(this,ammo);
    public abstract IFireBehaviour CreateFireBehaviour();
    public abstract AnimatedWeapon CreateView(Transform mount);
}
