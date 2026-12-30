using UnityEngine;

/// <summary>Routes selection changes to this player's observers, including initial and empty selections.</summary>
public sealed class WeaponPresentation : System.IDisposable
{
    readonly WeaponInventory inventory;
    readonly WeaponAudio audio;
    readonly ShotEvents shots;
    readonly WeaponEffects effects;
    readonly WeaponHud hud=new WeaponHud();
    public IWeaponView View { get; }

    public WeaponPresentation(WeaponInventory inventory,IWeaponView view,AudioSource source,ShotEvents shots)
    {
        this.inventory=inventory;
        View=view;
        audio=new WeaponAudio(source);
        this.shots=shots;
        effects=new WeaponEffects(shots,view);
        shots.DamageDealt+=hud.OnDamageDealt;
        try
        {
            OnWeaponChanged(null,inventory.EquippedWeapon);
            inventory.EquippedWeaponChanged+=OnWeaponChanged;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    void OnWeaponChanged(Weapon previous,Weapon current)
    {
        var status=current?.Status;
        hud.Observe(status);
        View.Observe(status);
        audio.Observe(status);
    }

    public void Tick(float dt)
    {
        audio.Tick();
        effects.Tick();
        View.Tick(dt);
    }

    public void Draw() => hud.Draw(View.Accent.color);

    public void Dispose()
    {
        inventory.EquippedWeaponChanged-=OnWeaponChanged;
        shots.DamageDealt-=hud.OnDamageDealt;
        effects.Dispose();
        hud.Observe(null);
        audio.Observe(null);
        View.Dispose();
    }
}
