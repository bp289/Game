using UnityEngine;

public sealed class ShotgunView : AnimatedWeapon
{
    public const string ModelName = "Player-Shotgun";
    public const float FieldOfView = 40f;
    readonly SkinnedMeshRenderer spent, fresh;

    public ShotgunView(Transform mount) : base(mount, ModelName, new Vector3(-1.8f, -3.6f, 0))
    {
        Bind("Arms", Paint(PistolView.TextureName));
        Bind("Shotgun", Paint(ModelName + "-PSX"));
        Bind("Chambers", Paint());
        var shells = Paint(ModelName + "-Shells");
        spent = Bind("Spent", shells);
        fresh = Bind("Fresh", shells);
    }

    protected override void SetReloadParts(float frame)
    {
        spent.enabled = frame >= 1 && frame < 49;
        fresh.enabled = frame >= 37;
    }
}
