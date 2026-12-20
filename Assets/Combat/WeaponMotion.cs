using UnityEngine;

public interface IWeaponMotion
{
    Vector3 Angles { get; }
    Vector3 Offset { get; }
    void Kick(Vector3 degreesPerSecond);
    void Advance(float dt);
}

/// <summary>One continuous movement layer per player, independent of the equipped weapon.</summary>
public sealed class WeaponMotion : IWeaponMotion
{
    readonly IMovementStatus movement;
    readonly System.Action<MovementCue,float> play;
    float stepLock;
    Locomotion previous;
    Vector3 twist, velocity, sway, translation;
    // One full arm swing spans two footfalls. Speed above a run adds width, not cadence.
    const float StepsPerSecond=2.4f;
    const float SwingWidth=.035f;
    float stride, running;
    bool initialized;
    public Vector3 Angles => twist+sway;
    public Vector3 Offset => translation+new Vector3(0,-twist.x*.0025f,twist.x*.001f);

    public WeaponMotion(IMovementStatus movement,System.Action<MovementCue,float> play=null)
    {
        this.play=play;
        this.movement=movement ?? throw new System.ArgumentNullException(nameof(movement));
    }

    public void Kick(Vector3 degreesPerSecond) => velocity+=degreesPerSecond;

    public void Advance(float dt)
    {
        if(dt<=0) return;
        stepLock-=dt;
        Locomotion state=movement.Motion;
        Vector3 v=state.LocalVelocity;
        float speed=Mathf.Sqrt(v.x*v.x+v.z*v.z);
        float lateral=Mathf.Clamp(v.x/18,-1,1);
        float vertical=Mathf.Clamp(v.y/16,-1,1);
        if(initialized)
        {
            if(!previous.Grounded && state.Grounded)
            {
                float impact=Mathf.Clamp01(-previous.LocalVelocity.y/18);
                Kick(new Vector3(210,0,-100)*impact);
                if(impact>.2f)
                {
                    play?.Invoke(MovementCue.Land,impact);
                    stepLock=.16f;
                }
            }
            if(state.Dashing && !previous.Dashing)
            {
                Kick(new Vector3(95,55*lateral,-110*lateral));
                play?.Invoke(MovementCue.Dash,1);
            }
            if(state.Sliding && !previous.Sliding) play?.Invoke(MovementCue.Slide,1);
            if(!state.Grounded && v.y>6 && previous.LocalVelocity.y<v.y-5)
            {
                Kick(new Vector3(110,0,65*lateral));
                play?.Invoke(MovementCue.Jump,1);
            }
        }
        previous=state;
        initialized=true;
        StepSpring(dt);

        // Keep the same phase across weapon changes and suspend footfalls in the air.
        bool stepping=state.Grounded && !state.Sliding && !state.Dashing && speed>.1f;
        float follow=1-Mathf.Exp(-17*dt);
        float pace=Mathf.Clamp01(speed/18f);
        if(stepping)
        {
            float cadence=Mathf.Lerp(1.55f,StepsPerSecond,pace);
            // Sound at the low point of the filtered bob, once per half-swing.
            float next=stride+Mathf.PI*cadence*dt;
            const float contact=.60f;
            if(stepLock<=0 && speed>1 && Mathf.Floor(next/Mathf.PI-contact)>Mathf.Floor(stride/Mathf.PI-contact))
                play?.Invoke(MovementCue.Step,Mathf.Lerp(.45f,1,pace));
            stride=Mathf.Repeat(next,Mathf.PI*2);
        }
        running=Mathf.Lerp(running,stepping ? pace : 0,follow);
        float width=1+.16f*Mathf.InverseLerp(18,36,speed);
        float swing=Mathf.Sin(stride)*running*width;
        float bounce=Mathf.Cos(2*stride)*running;
        float slide=state.Sliding?1:0, dash=state.Dashing?1:0;
        Vector2 turn=Vector2.ClampMagnitude(state.LookDelta/dt,420)*.009f;
        Vector3 angles=new Vector3(
            -turn.y+2.5f*vertical+.52f*bounce+8*dash-5*slide,
            -turn.x-2*lateral+2.5f*swing-6*slide,
            -turn.x*.6f-5*lateral+3*swing+22*slide-9*dash);
        Vector3 offset=new Vector3(
            -.016f*lateral-.003f*turn.x+SwingWidth*swing-.052f*slide,
            -.021f*vertical+.006f*bounce-.051f*dash-.034f*slide+.003f*turn.y,
            -.017f*running-.059f*dash+.012f*slide);
        sway=Vector3.Lerp(sway,angles,follow);
        translation=Vector3.Lerp(translation,offset,follow);
    }

    // Exact damped oscillator step keeps the same settling time at different frame rates.
    void StepSpring(float dt)
    {
        const float damping=16, frequency=31;
        float decay=Mathf.Exp(-damping*dt);
        float c=Mathf.Cos(frequency*dt), s=Mathf.Sin(frequency*dt)/frequency;
        Vector3 next=decay*((c+damping*s)*twist+s*velocity);
        velocity=decay*((c-damping*s)*velocity-(damping*damping+frequency*frequency)*s*twist);
        twist=next;
    }
}
