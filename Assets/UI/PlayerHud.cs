using UnityEngine;
using static PressHud;

/// <summary>Movement instruments and reticle.</summary>
public sealed class PlayerHud
{
    readonly IMovementStatus status;
    readonly float runSpeed, maxSpeed;

    public PlayerHud(IMovementStatus status, float runSpeed, float maxSpeed)
    {
        this.status=status;
        this.runSpeed=runSpeed;
        this.maxSpeed=Mathf.Max(.01f,maxSpeed);
    }

    public void Draw()
    {
        if(Event.current.type!=EventType.Repaint) return;
        float s=Scale, cx=Mathf.Floor(Screen.width*.5f), cy=Mathf.Floor(Screen.height*.5f);
        if(Cursor.lockState!=CursorLockMode.Locked)
        {
            Rect(cx-62*s,cy-17*s,124*s,34*s,Ink);
            Text("NIGHTGRID / 07",cx-41*s,cy-10*s,s,Heat);
            Text("CLICK TO RESUME",cx-44*s,cy+3*s,s,Paper);
            return;
        }
        Rect(cx-s-1,cy-s-1,2*s+2,2*s+2,Ink);
        Rect(cx-s,cy-s,2*s,2*s,Paper);
        for(int i=-1;i<=1;i+=2)
        {
            Rect(cx+i*4*s-1.5f*s,cy,3*s,s,Paper);
            Rect(cx,cy+i*4*s-1.5f*s,s,3*s,Paper);
        }

        float x=9*s,y=Screen.height-48*s;
        Rect(x,y,123*s,39*s,Ink);
        Rect(x,y,2*s,39*s,Mint);
        Text("STAMINA",x+7*s,y+6*s,s,Paper);
        Text("DASH",x+7*s,y+17*s,s,Paper);
        Text("SPEED",x+7*s,y+28*s,s,Paper);
        float slot=66*s/status.Capacity;
        for(int i=0;i<status.Capacity;i++)
        {
            float start=x+52*s+i*slot, w=slot-2*s;
            Rect(start,y+6*s,w,7*s,Track);
            Rect(start,y+6*s,w*Mathf.Clamp01(status.Stamina-i),7*s,status.Stamina>=i+1?Mint:Heat);
        }
        Rect(x+52*s,y+18*s,64*s,4*s,Track);
        Rect(x+52*s,y+18*s,64*s*status.DashReadyFraction,4*s,Mint);
        float speed=status.Speed;
        Color tint=speed>runSpeed+.1f ? Heat : Mint;
        Rect(x+52*s,y+29*s,17*s,4*s,Track);
        Rect(x+52*s,y+29*s,17*s*Mathf.Clamp01(speed/maxSpeed),4*s,tint);
        Text(speed.ToString("00.0",System.Globalization.CultureInfo.InvariantCulture)+" M/S",x+73*s,y+28*s,s,tint);
    }
}
