using UnityEngine;

/// <summary>Connects Unity lifecycle events to the character, input and HUD. Attach to the player object with a child camera.</summary>
[RequireComponent(typeof(CharacterController))]
public class Runner : MonoBehaviour
{
    /// <summary>Movement and camera tuning copied into <see cref="MovementSettings"/> during initialization.</summary>
    public float speed=18, jumpSpeed=13, gravity=35, dashSpeed=42, sensitivity=2;
    /// <summary>Number of stamina segments available at full charge.</summary>
    [Min(1)] public int capacity=3;
    /// <summary>Seconds required to regenerate one point after the recharge delay.</summary>
    [Min(.1f)] public float secondsPerPoint=1.25f;
    /// <summary>Air braking acceleration and horizontal wall jump speed.</summary>
    public float counterAcceleration=150, wallPush=14;
    [Header("First person")]
    [Tooltip("Horizontal weapon position in camera space. Increase to move right.")]
    [Range(-.06f,.38f)] public float viewmodelX=.275f;
    WeaponLab lab;
    WeaponLayouts layouts;
    [Header("Strafing")]
    [Min(0)] public float airAcceleration = 24f;
    [Min(0)] public float groundAcceleration = 162f;
    [Min(0)] public float friction = 5.5f;
    [Min(0)] public float stopSpeed = 4f;
    [Min(0)] public float airWishSpeed = 18f;
    Character character;
    PlayerHud hud;
    AudioSource movementSource;

    // The Unity entry point wires dependencies. Gameplay classes need no scene lookups.
    protected virtual CharacterFactory CreateCharacterFactory() => new CharacterFactory(new WeaponFactory());
    protected virtual IWeaponMotion CreateWeaponMotion(IMovementStatus status)
    {
        if(!movementSource) movementSource=gameObject.AddComponent<AudioSource>();
        var sounds=new MovementSounds(movementSource);
        return new WeaponMotion(status,sounds.Play);
    }
    protected virtual IWeaponView CreateWeaponView(Camera eye) =>
        new WeaponView(eye, () => viewmodelX, CreateWeaponMotion(character.Status), layouts);

    /// <summary>Builds the character and HUD when first enabled or after a script reload.</summary>
    void OnEnable()
    {
        var eye = GetComponentInChildren<Camera>();
        if (character == null) BuildCharacter(eye);
        ConfigureCamera(eye);
        layouts = LoadWeaponLayouts();
        InitializeWeapons(eye);
        Capture(!lab || !lab.Visible);
    }

    void ConfigureCamera(Camera eye)
    {
        if (!eye.TryGetComponent<RetroPrint>(out var print))
            print = eye.gameObject.AddComponent<RetroPrint>();
        print.Movement = character.Status;
    }

    WeaponLayouts LoadWeaponLayouts()
    {
        var source = Resources.Load<WeaponLayouts>("WeaponLayouts");
        return TryGetComponent(out lab) ? lab.Initialize(source) : source;
    }

    void InitializeWeapons(Camera eye)
    {
        if (!TryGetComponent<PlayerWeapons>(out var combat))
            combat = gameObject.AddComponent<PlayerWeapons>();
        combat.Initialize(eye, character.Weapons, () => CreateConfiguredWeaponView(eye));
    }

    IWeaponView CreateConfiguredWeaponView(Camera eye)
    {
        var view = CreateWeaponView(eye);
        if (view != null && GetWeaponFitOverride(lab) is WeaponFit fit)
        {
            view.PositionOffset = fit.offset;
            view.Size = fit.size;
            view.Yaw = fit.yaw;
        }
        return view;
    }

    static WeaponFit? GetWeaponFitOverride(bool inWeaponLab)
    {
        float x = 0.15f, y = -0.05f, z = 0f;
        if (inWeaponLab) return null;
        return new WeaponFit
        {

            offset = new Vector3(x, y, z),
            size = 1.1f,
            yaw = -5f
        };
    }

    void BuildCharacter(Camera eye)
    {
        var settings = new MovementSettings
        {
            speed = speed, jumpSpeed = jumpSpeed, gravity = gravity,
            dashSpeed = dashSpeed, sensitivity = sensitivity, capacity = capacity,
            secondsPerPoint = secondsPerPoint, counterAcceleration = counterAcceleration,
            wallPush = wallPush, groundAcceleration = groundAcceleration,
            friction = friction, stopSpeed = stopSpeed, airWishSpeed = airWishSpeed,
            airAcceleration = airAcceleration
        };
        character = CreateCharacterFactory().Create(GetComponent<CharacterController>(), eye, settings);
        hud = new PlayerHud(character.Status, settings.speed, settings.dashSpeed);
    }

    static (CursorLockMode mode, bool visible) GetCursorState(bool captured) =>
        captured ? (CursorLockMode.Locked, false) : (CursorLockMode.None, true);

    static void Capture(bool on)
    {
        var state = GetCursorState(on);
        Cursor.lockState = state.mode;
        Cursor.visible = state.visible;
    }

    void Update()
    {
        if(lab)
        {
            if(Input.GetKeyDown(KeyCode.F1)) { lab.Toggle(); return; }
            if(lab.Visible) return;
        }
        if(Input.GetKeyDown(KeyCode.Escape)) Capture(false);
        if(Input.GetMouseButtonDown(0)) Capture(true);
        if(Cursor.lockState!=CursorLockMode.Locked) return;
        character.Tick(PlayerInput.Read(), Mathf.Min(.04f, Time.deltaTime));
    }

    public void AddImpulse(Vector3 impulse) => character?.AddImpulse(impulse);

    void OnControllerColliderHit(ControllerColliderHit hit) => character?.OnContact(hit.normal);
    void OnGUI() => hud?.Draw();
}
