using UnityEngine;

/// <summary>A suspended plate that recoils on a hit and returns after being broken.</summary>
public sealed class PracticeTarget : MonoBehaviour, IShotTarget
{
    Vector3 home, velocity;
    float health=100, returnAt, flashUntil;
    PracticeRange owner;

    public void Initialize(PracticeRange range)
    {
        owner=range;
        home=transform.localPosition;
    }

    public bool TakeHit(float damage,Vector3 direction)
    {
        if(health<=0 || !isActiveAndEnabled) return false;
        flashUntil=Time.time+.105f;
        var localDirection=transform.parent.InverseTransformDirection(direction);
        velocity=Vector3.ClampMagnitude(velocity+localDirection*(damage*.082f),18f);
        health-=damage;
        if(health<=0)
        {
            owner.RecordBrokenPlate();
            returnAt=Time.time+2.25f;
            gameObject.SetActive(false);
        }
        return true;
    }

    // The range keeps the respawn timer running while the plate is inactive.
    public void Tick()
    {
        if(health<=0)
        {
            if(Time.time<returnAt) return;
            health=100;
            transform.localPosition=home;
            velocity=Vector3.zero;
            gameObject.SetActive(true);
        }
        transform.localPosition=Vector3.SmoothDamp(transform.localPosition,home,ref velocity,.32f);
        transform.localScale=Vector3.one*(Time.time<flashUntil ? 1.14f : 1);
    }
}
