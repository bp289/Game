using UnityEngine;
using static PressHud;
using Gun = WeaponRack.Gun;

public static class WeaponHud
{
    public static void Draw(WeaponRack rack, float hitUntil, int kills, Color accent, float pickupUntil)
    {
        if(Event.current.type!=EventType.Repaint || Cursor.lockState!=CursorLockMode.Locked) return;
        float s=Scale,x=Screen.width-132*s,y=Screen.height-48*s;
        string info=rack.Rounds+" / "+rack.Reserve;
        float fill=rack.Reloading ? rack.ReloadProgress(Time.time) : rack.Charging ? rack.Charge :
            rack.Current==Gun.Mini && rack.Spin>0 ? rack.Spin : (float)rack.Rounds/rack.Capacity;
        string prompt=rack.Reloading ? "RELOADING" : rack.Rounds==0 && rack.Reserve==0 ? "FIND AMMO" :
            Time.time<pickupUntil ? "AMMO +" : rack.Charging ? Mathf.RoundToInt(100*rack.Charge)+"%" :
            rack.Remaining(Time.time)>.2f ? "CYCLING" : "";
        if(prompt.Length>0)
        {
            float w=(prompt.Length*6+8)*s;
            Rect(x+123*s-w,y-18*s,w,16*s,Ink);
            Text(prompt,x+127*s-w,y-14*s,s,rack.Rounds==0?Heat:Mint);
        }

        Rect(x,y,123*s,39*s,Ink);
        Rect(x+121*s,y,2*s,39*s,accent);
        Text("0"+((int)rack.Current+1),x+6*s,y+5*s,2*s,accent);
        Text(WeaponRack.Names[(int)rack.Current],x+34*s,y+5*s,s,Paper);
        Text(info,x+34*s,y+15*s,s,accent);
        Rect(x+6*s,y+22*s,22*s,2*s,Track);
        Rect(x+6*s,y+22*s,22*s*fill,2*s,accent);
        Text("1-5",x+6*s,y+28*s,s,Paper);
        Text("PLATES / "+kills.ToString("000"),x+34*s,y+28*s,s,Paper);
        if(Time.time<hitUntil)
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
                Rect(Screen.width*.5f+i*5*s-s,Screen.height*.5f+j*5*s-s,2*s,2*s,Heat);
    }
}
