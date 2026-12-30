using UnityEngine;

public sealed class PistolView : AnimatedWeapon
{
    public const string ModelName = "Player-Pistol";
    public const string TextureName = "Player-Pistol-PSX";
    public override float FieldOfView => 60f;
    public override Vector3 GripPivot => new Vector3(.14f,-.09f,.42f);
    public override float FlashScale => .5f;
    readonly SkinnedMeshRenderer loader, cartridges;

    public PistolView(Transform mount) : base(mount, ModelName, new Vector3(-2, -12, 0))
    {
        var paint = Paint(TextureName);
        Bind("Pistol", paint);
        loader = Bind("Loader", paint);
        cartridges = Bind("Cartridges", paint);
    }

    protected override void SetReloadParts(float frame)
    {
        loader.enabled = frame >= 17 && frame <= 69;
        cartridges.enabled = frame >= 17 && frame <= 111;
    }
}
