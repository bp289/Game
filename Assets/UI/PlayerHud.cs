using UnityEngine;
using static PressHud;

/// <summary>Movement instruments and reticle.</summary>
public sealed class PlayerHud
{
    readonly IMovementStatus status;

    public PlayerHud(IMovementStatus status) => this.status=status;

    public static void DrawCrosshair()
    {
        float s=Scale, cx=Mathf.Floor(Screen.width*.5f), cy=Mathf.Floor(Screen.height*.5f);
        Rect(cx-s-1,cy-s-1,2*s+2,2*s+2,Ink);
        Rect(cx-s,cy-s,2*s,2*s,Paper);
        for(int i=-1;i<=1;i+=2)
        {
            Rect(cx+i*4*s-1.5f*s,cy,3*s,s,Paper);
            Rect(cx,cy+i*4*s-1.5f*s,s,3*s,Paper);
        }
    }

    public void Draw(float dashSpeed)
    {
        if(Event.current.type!=EventType.Repaint || Cursor.lockState!=CursorLockMode.Locked) return;
        DrawCrosshair();
        float s=Scale;
        float x=9*s,y=Screen.height-48*s;
        Rect(x,y,123*s,39*s,Background);
        Text("STAMINA",x+7*s,y+6*s,s,Paper);
        Text("DASH",x+7*s,y+17*s,s,Paper);
        Text("SPEED",x+7*s,y+28*s,s,Paper);
        float slot=66*s/status.Capacity;
        for(int i=0;i<status.Capacity;i++)
        {
            float start=x+52*s+i*slot, w=slot-2*s;
            Rect(start,y+6*s,w,7*s,Ink);
            Rect(start,y+6*s,w*Mathf.Clamp01(status.Stamina-i),7*s,Paper);
        }
        Rect(x+52*s,y+18*s,64*s,4*s,Ink);
        Rect(x+52*s,y+18*s,64*s*status.DashReadyFraction,4*s,Paper);
        float speed=status.Speed;
        Rect(x+52*s,y+29*s,17*s,4*s,Ink);
        Rect(x+52*s,y+29*s,17*s*Mathf.Clamp01(speed/Mathf.Max(.01f,dashSpeed)),4*s,Paper);
        Text(speed.ToString("00.0",System.Globalization.CultureInfo.InvariantCulture)+" M/S",x+73*s,y+28*s,s,Paper);
    }
}
