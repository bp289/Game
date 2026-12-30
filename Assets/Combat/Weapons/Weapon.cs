using System;

/// <summary>Commands for a single owned weapon. Observers receive only Status.</summary>
public sealed class Weapon
{
    readonly IWeaponManager manager;
    readonly IFireBehaviour fire;
    bool pressed, held;
    internal WeaponInventory Owner { get; set; }
    internal bool Executing { get; private set; }
    bool CanAct => Owner?.EquippedWeapon==this && !Owner.Changing && !Executing;
    public IWeaponObservable Status => manager;
    public WeaponData Data => Status.Data;

    public Weapon(IWeaponManager manager,IFireBehaviour fire)
    {
        this.manager=manager ?? throw new ArgumentNullException(nameof(manager));
        this.fire=fire ?? throw new ArgumentNullException(nameof(fire));
    }

    internal void Equip(float now) => manager.Equip(now);

    public void SetFireDelay(float seconds) => manager.SetFireDelay(seconds);

    public void TriggerPressed()
    {
        if(CanAct && !held) pressed=held=true;
    }

    public void TriggerReleased() => held=false;

    public void CancelAction()
    {
        if(Executing) return;
        pressed=held=false;
        Executing=true;
        try { manager.CancelAction(); }
        finally { Executing=false; }
    }

    public void Reload(float now)
    {
        if(!CanAct) return;
        Executing=true;
        try { manager.Reload(now); }
        finally { Executing=false; }
    }

    internal bool Collect()
    {
        if(!CanAct) return false;
        Executing=true;
        try { return manager.Collect(); }
        finally { Executing=false; }
    }

    public void Tick(float now,in ShotContext shot)
    {
        if(!CanAct) return;
        Executing=true;
        try
        {
            bool click=pressed;
            pressed=false;
            if(manager.Tick(now,click,held)) fire.Fire(shot);
        }
        finally { Executing=false; }
    }
}
