using UnityEngine;
using static PressHud;

/// <summary>Updates formatted ammo on the firing, refill or pickup call stack. Progress uses the live clock.</summary>
public sealed class WeaponHud
{
    IWeaponObservable weapon;
    float pickupUntil, hitUntil;
    string label, rounds, ammoDetail;

    public void Observe(IWeaponObservable next)
    {
        if(weapon!=null)
        {
            weapon.AmmoChanged-=RefreshAmmo;
            weapon.AmmoCollected-=OnAmmoCollected;
        }
        weapon=next;
        pickupUntil=0;
        if(weapon==null) return;
        label=weapon.Data.DisplayName.ToUpperInvariant();
        RefreshAmmo();
        weapon.AmmoChanged+=RefreshAmmo;
        weapon.AmmoCollected+=OnAmmoCollected;
    }

    void RefreshAmmo()
    {
        rounds=weapon.Rounds.ToString("00");
        ammoDetail=weapon.Data.UsesReload ? "RESERVE "+weapon.Reserve.ToString("00") :
            "MAX "+weapon.Capacity.ToString("00");
    }

    // A hit can arrive after a switch. Leave its timer alone when the ammo display rebinds.
    internal void OnDamageDealt(RaycastHit hit,float damage) => hitUntil=Time.time+.105f;

    void OnAmmoCollected() => pickupUntil=Time.time+1.25f;

    /// <summary>Optional level statistic in the spare row of the ammunition panel.</summary>
    public static void DrawCounter(string label,int count)
    {
        if(Event.current.type!=EventType.Repaint || Cursor.lockState!=CursorLockMode.Locked) return;
        float s=Scale;
        Text(label+" / "+count.ToString("000"),Screen.width-98*s,Screen.height-20*s,s,Paper);
    }

    public void Draw()
    {
        if(weapon==null || Event.current.type!=EventType.Repaint || Cursor.lockState!=CursorLockMode.Locked) return;
        float s=Scale,x=Screen.width-132*s,y=Screen.height-48*s;
        float fill=weapon.Reloading ? weapon.ReloadProgress(Time.time) : (float)weapon.Rounds/weapon.Capacity;
        string prompt=weapon.Reloading ? "RELOADING" : weapon.Rounds==0 && weapon.Reserve==0 ? "FIND AMMO" :
            Time.time<pickupUntil ? "AMMO +" : "";
        if(prompt.Length>0)
        {
            float w=(prompt.Length*6+8)*s;
            Rect(x+123*s-w,y-18*s,w,16*s,Background);
            Text(prompt,x+127*s-w,y-14*s,s,Paper);
        }

        Rect(x,y,123*s,39*s,Background);
        Text(rounds,x+6*s,y+5*s,2*s,Paper);
        Text(label,x+34*s,y+5*s,s,Paper);
        Text(ammoDetail,x+34*s,y+15*s,s,Paper);
        Rect(x+6*s,y+22*s,22*s,2*s,Ink);
        Rect(x+6*s,y+22*s,22*s*fill,2*s,Paper);
        Text("AMMO",x+6*s,y+28*s,s,Paper);
        if(Time.time<hitUntil)
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
                Rect(Screen.width*.5f+i*5*s-s,Screen.height*.5f+j*5*s-s,2*s,2*s,Paper);
    }
}
