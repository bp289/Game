using UnityEngine;
using static PressHud;

public static class WeaponHud
{
    public static void Draw(WeaponRack rack, float hitUntil, int kills, Color accent, float pickupUntil)
    {
        if(Event.current.type!=EventType.Repaint || Cursor.lockState!=CursorLockMode.Locked) return;
        float s=Scale,x=Screen.width-132*s,y=Screen.height-48*s;
        float fill=rack.Reloading ? rack.ReloadProgress(Time.time) : (float)rack.Rounds/rack.Capacity;
        string prompt=rack.Reloading ? "RELOADING" : rack.Rounds==0 && rack.Reserve==0 ? "FIND AMMO" :
            Time.time<pickupUntil ? "AMMO +" : "";
        if(prompt.Length>0)
        {
            float w=(prompt.Length*6+8)*s;
            Rect(x+123*s-w,y-18*s,w,16*s,Ink);
            Text(prompt,x+127*s-w,y-14*s,s,rack.Rounds==0?Heat:Silver);
        }

        Frame(x,y,123*s,39*s,s);
        Text(rack.Rounds.ToString("00"),x+6*s,y+5*s,2*s,accent);
        Text(rack.Current==WeaponSlot.Shotgun ? "SHOTGUN" : "REVOLVER",x+34*s,y+5*s,s,Paper);
        Text("RESERVE "+rack.Reserve.ToString("00"),x+34*s,y+15*s,s,accent);
        Rect(x+6*s,y+22*s,22*s,2*s,Track);
        Rect(x+6*s,y+22*s,22*s*fill,2*s,accent);
        Text("AMMO",x+6*s,y+28*s,s,Paper);
        Text("PLATES / "+kills.ToString("000"),x+34*s,y+28*s,s,Paper);
        if(Time.time<hitUntil)
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
                Rect(Screen.width*.5f+i*5*s-s,Screen.height*.5f+j*5*s-s,2*s,2*s,Heat);
    }
}
