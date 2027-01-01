using UnityEngine;

/// <summary>Stores only the player's explicit overrides. Scene defaults remain on Runner.</summary>
public sealed class MovementPreferences
{
    readonly string prefix;
    public MovementSettings Defaults { get; }

    public MovementPreferences(MovementSettings defaults,string prefix="maidgame.Movement.")
    {
        Defaults=defaults;
        this.prefix=prefix;
    }

    public MovementSettings Load()
    {
        var s=Defaults;
        s.speed=Read(nameof(s.speed),s.speed,1,28);
        s.jumpSpeed=Read(nameof(s.jumpSpeed),s.jumpSpeed,1,35);
        s.gravity=Read(nameof(s.gravity),s.gravity,5,90);
        s.dashSpeed=Read(nameof(s.dashSpeed),s.dashSpeed,s.speed,85);
        s.wallPush=Read(nameof(s.wallPush),s.wallPush,0,40);
        s.capacity=Mathf.RoundToInt(Read(nameof(s.capacity),s.capacity,1,10));
        s.secondsPerPoint=Read(nameof(s.secondsPerPoint),s.secondsPerPoint,.1f,5);
        s.sensitivity=Read(nameof(s.sensitivity),s.sensitivity,.1f,10);
        s.fieldOfView=Read(nameof(s.fieldOfView),s.fieldOfView,MovementSettings.MinFov,MovementSettings.MaxFov);
        return s;
    }

    float Read(string name,float fallback,float min,float max)
    {
        string key=prefix+name;
        return PlayerPrefs.HasKey(key) ? Mathf.Clamp(PlayerPrefs.GetFloat(key),min,max) : fallback;
    }

    // Values left at their defaults keep following the Runner in each scene.
    public void Save(MovementSettings s)
    {
        void Write(string name,float value,float original)
        {
            if(Mathf.Approximately(value,original)) PlayerPrefs.DeleteKey(prefix+name);
            else PlayerPrefs.SetFloat(prefix+name,value);
        }
        Write(nameof(s.speed),s.speed,Defaults.speed);
        Write(nameof(s.jumpSpeed),s.jumpSpeed,Defaults.jumpSpeed);
        Write(nameof(s.gravity),s.gravity,Defaults.gravity);
        Write(nameof(s.dashSpeed),s.dashSpeed,Defaults.dashSpeed);
        Write(nameof(s.wallPush),s.wallPush,Defaults.wallPush);
        Write(nameof(s.capacity),s.capacity,Defaults.capacity);
        Write(nameof(s.secondsPerPoint),s.secondsPerPoint,Defaults.secondsPerPoint);
        Write(nameof(s.sensitivity),s.sensitivity,Defaults.sensitivity);
        Write(nameof(s.fieldOfView),s.fieldOfView,Defaults.fieldOfView);
        PlayerPrefs.Save();
    }
}
