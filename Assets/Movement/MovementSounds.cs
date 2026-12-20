using UnityEngine;

public enum MovementCue { Step, Jump, Land, Dash, Slide }

/// <summary>Local movement foley. The movement animation supplies timing and impact strength.</summary>
public sealed class MovementSounds
{
    readonly AudioSource source;
    readonly AudioClip[] boots=new AudioClip[4];
    readonly AudioClip jump,land,dash,slide;
    int step;

    public MovementSounds(AudioSource source)
    {
        this.source=source;
        for(int i=0;i<boots.Length;i++) boots[i]=Resources.Load<AudioClip>("Sound/Boot"+i);
        jump=Resources.Load<AudioClip>("Sound/Jump");
        land=Resources.Load<AudioClip>("Sound/Land");
        dash=Resources.Load<AudioClip>("Sound/Dash");
        slide=Resources.Load<AudioClip>("Sound/Slide");
    }

    public void Play(MovementCue cue,float strength)
    {
        if(!source) return;
        float gain=Mathf.Clamp01(strength);
        switch(cue)
        {
            case MovementCue.Step:
                source.PlayOneShot(boots[step],.21f*gain);
                step=(step+1)%boots.Length;
                break;
            case MovementCue.Jump: source.PlayOneShot(jump,.19f*gain); break;
            case MovementCue.Land: source.PlayOneShot(land,.32f*gain); break;
            case MovementCue.Dash: source.PlayOneShot(dash,.26f*gain); break;
            case MovementCue.Slide: source.PlayOneShot(slide,.21f*gain); break;
        }
    }
}
