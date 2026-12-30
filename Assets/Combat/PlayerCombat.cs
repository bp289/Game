using UnityEngine;

/// <summary>Wires input, shot simulation and presentation for one player, independent of the level.</summary>
[DefaultExecutionOrder(10)]
public sealed class PlayerCombat : MonoBehaviour
{
    Camera eye;
    AudioSource source;
    readonly ShotEvents shots=new ShotEvents();
    System.Action<Projectile> launch;
    PlayerWeapons input;
    WeaponPresentation presentation;
    System.Func<IWeaponView> createView;

    public WeaponInventory Inventory { get; private set; }
    public IWeaponView View => presentation?.View;
    public bool AcceptsInput { get; private set; }

    // AddComponent invokes OnEnable before Runner can supply dependencies.
    public void Initialize(Camera camera,WeaponInventory weapons,System.Func<IWeaponView> create)
    {
        if(presentation!=null) return;
        eye=camera;
        Inventory=weapons;
        createView=create;
        if(isActiveAndEnabled) Bind();
    }

    void OnEnable()
    {
        if(createView!=null && presentation==null) Bind();
    }

    void Bind()
    {
        if(!source) source=gameObject.AddComponent<AudioSource>();
        try
        {
            if(!TryGetComponent<ProjectileSimulation>(out var projectiles))
                projectiles=gameObject.AddComponent<ProjectileSimulation>();
            launch=projectiles.Launch;
            presentation=new WeaponPresentation(Inventory,createView(),source,shots);
            input=new PlayerWeapons(Inventory);
        }
        catch
        {
            enabled=false;
            throw;
        }
    }

    void Update()
    {
        if(Time.timeScale==0)
        {
            // Mouse-up may happen over the menu. Release the trigger without cancelling a reload.
            if(AcceptsInput) Inventory.EquippedWeapon?.TriggerReleased();
            AcceptsInput=false;
            return;
        }
        AcceptsInput=input!=null && Cursor.lockState==CursorLockMode.Locked &&
            Application.isFocused && !Input.GetKeyDown(KeyCode.Backspace);
        if(AcceptsInput) input.ReadWeaponSelection(Time.time);
        else input?.CancelAction();
    }

    void LateUpdate()
    {
        if(input==null) return;
        if(AcceptsInput)
        {
            var aim=eye.transform;
            var shot=new ShotContext(transform,aim.position,aim.rotation,launch,shots);
            input.Tick(Time.time,shot);
        }
        presentation.Tick(AcceptsInput ? Time.deltaTime : 0);
    }

    void OnGUI() => presentation?.Draw();

    void OnDisable()
    {
        AcceptsInput=false;
        input?.CancelAction();
        input=null;
        if(source) source.Stop();
        launch=null;
        presentation?.Dispose();
        presentation=null;
    }
}
