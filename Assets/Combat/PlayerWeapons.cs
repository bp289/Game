using UnityEngine;

/// <summary>Translates weapon input into inventory and equipped-weapon commands.</summary>
public sealed class PlayerWeapons
{
    readonly WeaponInventory inventory;
    bool focused;

    public PlayerWeapons(WeaponInventory inventory) => this.inventory=inventory;

    public void CancelAction()
    {
        focused=false;
        inventory.EquippedWeapon?.CancelAction();
    }

    public void ReadWeaponSelection(float now)
    {
        for(int i=0;i<inventory.Weapons.Count && i<9;i++)
        {
            if(!Input.GetKeyDown(KeyCode.Alpha1+i)) continue;
            inventory.EquipWeapon(i,now);
            return;
        }
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0) inventory.Cycle(wheel>0 ? -1 : 1,now);
    }

    public void Tick(float now,in ShotContext shot)
    {
        var weapon=inventory.EquippedWeapon;
        if(weapon!=null)
        {
            if(Input.GetKeyDown(KeyCode.R)) weapon.Reload(now);
            // The click that captures the cursor only resumes play.
            if(focused)
            {
                if(Input.GetMouseButtonDown(0)) weapon.TriggerPressed();
                if(Input.GetMouseButtonUp(0)) weapon.TriggerReleased();
                weapon.Tick(now,shot);
            }
        }
        focused=true;
    }
}
