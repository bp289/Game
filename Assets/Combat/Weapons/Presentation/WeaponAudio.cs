using UnityEngine;

/// <summary>Follows a single weapon. Reload audio is timed to the authored animation.</summary>
public sealed class WeaponAudio
{
    readonly AudioSource source;
    readonly AudioClip pickup=Resources.Load<AudioClip>("Sound/Pickup");
    IWeaponObservable weapon;
    bool cuePending;

    public WeaponAudio(AudioSource source) => this.source=source;

    public void Observe(IWeaponObservable next)
    {
        if(weapon!=null)
        {
            weapon.Fired-=OnFired;
            weapon.AmmoCollected-=OnAmmoCollected;
            weapon.ReloadStarted-=OnReloadStarted;
            weapon.ReloadCancelled-=ClearCue;
            weapon.ReloadCompleted-=ClearCue;
        }
        weapon=next;
        cuePending=false;
        if(weapon==null) return;
        weapon.Fired+=OnFired;
        weapon.AmmoCollected+=OnAmmoCollected;
        weapon.ReloadStarted+=OnReloadStarted;
        weapon.ReloadCancelled+=ClearCue;
        weapon.ReloadCompleted+=ClearCue;
        cuePending=weapon.Reloading && weapon.ReloadProgress(Time.time)<weapon.Data.ReloadCue;
    }

    void OnFired()
    {
        var data=weapon.Data;
        if(data.ShotSound) source.PlayOneShot(data.ShotSound,data.ShotVolume);
    }

    void OnAmmoCollected() => source.PlayOneShot(pickup,.32f);
    void OnReloadStarted() => cuePending=true;
    void ClearCue() => cuePending=false;

    public void Tick()
    {
        if(!cuePending || weapon.ReloadProgress(Time.time)<weapon.Data.ReloadCue) return;
        cuePending=false;
        if(weapon.Data.ReloadSound) source.PlayOneShot(weapon.Data.ReloadSound,.5f);
    }
}
