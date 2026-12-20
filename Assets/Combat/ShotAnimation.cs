using UnityEngine;

/// <summary>Stateless animation contract. Time, trigger power and twist direction come from the firing player.</summary>
public interface IShotAnimation
{
    ShotPose Sample(float seconds,float power,float side);
}

/// <summary>Local pose deltas. Angles are degrees, translations are metres. A default pose is idle.</summary>
public struct ShotPose
{
    public Vector3 Offset, Angles, GripImpulse, GunAngles, FlashScale;
    public float Slip, Hammer, Bolt, Cylinder, FlashRoll, SupportPitch, SupportRoll, CellCompression;
}

/// <summary>The equipped weapon's clock. Continue an unfinished wrist arc on rapid fire.</summary>
public sealed class ShotPlayback
{
    IShotAnimation animation;
    float started, power, side=1;
    Vector3 residualAngles, residualOffset;

    public void Reset()
    {
        animation=null;
        residualAngles=residualOffset=Vector3.zero;
    }

    public Vector3 Fire(IShotAnimation next,float now,float triggerPower)
    {
        bool repeating=animation!=null;
        var previous=Sample(now);
        animation=next;
        started=now;
        power=triggerPower;
        side=-side;
        var initial=animation.Sample(0,power,side);
        residualAngles=repeating ? previous.Angles-initial.Angles : Vector3.zero;
        residualOffset=repeating ? previous.Offset-initial.Offset : Vector3.zero;
        return initial.GripImpulse;
    }

    public ShotPose Sample(float now)
    {
        if(animation==null) return default;
        float age=now-started;
        ShotPose pose=animation.Sample(age,power,side);
        // Preserve the wrist at the transition, but let the flash and action fire immediately.
        if(age<.032f)
        {
            float carry=1-Mathf.SmoothStep(0,1,age/.032f);
            pose.Angles+=residualAngles*carry;
            pose.Offset+=residualOffset*carry;
        }
        return pose;
    }
}

/// <summary>Draw the weapon back, tip up around the wrist, then carry the wrist past neutral.</summary>
public sealed class ScriptedShotAnimation : IShotAnimation
{
    readonly float rise, lift, travel, roll, cycle, flash, spring;

    public ScriptedShotAnimation(float rise,float lift,float travel,float roll,
        float cycle=.23f,float flash=.068f,float spring=1)
    {
        if(rise<=0 || cycle<=0 || flash<=0)
            throw new System.ArgumentException("Animation durations must be positive.");
        this.rise=rise;
        this.lift=lift;
        this.travel=travel;
        this.roll=roll;
        this.cycle=cycle;
        this.flash=flash;
        this.spring=spring;
    }

    static float Ease(float t,float a,float b) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

    static float Pulse(float t,float peak)
    {
        float x=Mathf.Max(0,t/peak);
        return x*Mathf.Exp(1-x);
    }

    public ShotPose Sample(float seconds,float power,float side)
    {
        if(seconds<0 || seconds>Mathf.Max(12*rise,Mathf.Max(.23f,Mathf.Max(cycle,flash)))) return default;
        float strength=Mathf.Lerp(.5f,1,power);
        float t=seconds/rise;
        // Fast initial punch, a brief apex and a longer, curved recovery.
        float liftCurve=Ease(t,-.13f,.84f)-1.13f*Ease(t,1.02f,3.34f)+.13f*Ease(t,3.34f,5.1f);
        float kick=strength*liftCurve;
        float back=strength*(Pulse(t+.055f,.41f)-.16f*Pulse(t-1.7f,1));
        float twist=strength*(Pulse(t-.22f,1.26f)-.42f*Pulse(t-2.4f,1.04f));
        float strike=strength*Pulse(seconds+.004f,.018f);
        float slip=strike-.27f*kick;
        float cock=Ease(seconds,.065f,.15f)-Ease(seconds,.15f,.225f);
        float bolt=Ease(seconds,0,cycle*.21f)-Ease(seconds,cycle*.38f,cycle);
        float life=Mathf.Clamp01(seconds/flash);
        float width=(.73f+Pulse(life,.24f)*.62f)*(1-life)*strength;
        return new ShotPose {
            GripImpulse=new Vector3(-75,side*64,side*140)*(strength*spring),
            Angles=new Vector3(-lift*kick,side*2*twist,roll*twist),
            Offset=new Vector3(.023f*twist,.023f*kick,-travel*back),
            GunAngles=new Vector3(-5*slip,side*slip,side*2*slip),
            Slip=.012f*slip,
            Hammer=29*strike-48*cock,
            Bolt=.048f*bolt*strength,
            Cylinder=60*(1-Ease(seconds,.061f,.159f))-6*(Ease(seconds,.125f,.159f)-Ease(seconds,.159f,.212f)),
            FlashScale=new Vector3(width,width,1.28f*(1-life)),
            FlashRoll=side*(14+45*life),
            SupportPitch=6*(back-kick), SupportRoll=-4*twist,
            CellCompression=.04f*back
        };
    }
}
