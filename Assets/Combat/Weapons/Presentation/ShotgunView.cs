using UnityEngine;

public sealed class ShotgunView : AnimatedWeapon
{
    public const string ModelName = "Player-Shotgun";
    public const string TextureName = "Player-Shotgun-PSX";
    public const string ShellTextureName = "Player-Shotgun-Shells";
    public override float FieldOfView => 40f;
    public override Vector3 GripPivot => new Vector3(.091f,-.152f,.263f);
    public override float FlashScale => .76f;
    readonly SkinnedMeshRenderer spent, fresh;

    public ShotgunView(Transform mount) : base(mount, ModelName, new Vector3(-1.8f, -3.6f, 0))
    {
        Bind("Arms", Paint(PistolView.TextureName));
        Bind("Shotgun", Paint(TextureName));
        Bind("Chambers", Paint());
        var shells = Paint(ShellTextureName);
        spent = Bind("Spent", shells);
        fresh = Bind("Fresh", shells);
    }

    protected override void SetReloadParts(float frame)
    {
        spent.enabled = frame >= 1 && frame < 49;
        fresh.enabled = frame >= 37;
    }
}
