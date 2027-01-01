using UnityEngine;
using static PressHud;

/// <summary>Edits this player immediately. Only an explicit save changes local preferences.</summary>
public sealed class PlayerSettingsMenu
{
    float savedUntil;

    public bool Draw(Character player,MovementPreferences preferences)
    {
        Rect(0,0,PanelWidth,PlayerPanelHeight,Background);
        Text("PLAYER SETTINGS",10,11,1,Paper);
        var s=player.MovementSettings;
        GUI.changed=false;
        s.speed=Slider(26,"Run speed",s.speed,1,28);
        s.jumpSpeed=Slider(44,"Jump speed",s.jumpSpeed,1,35);
        s.gravity=Slider(62,"Gravity",s.gravity,5,90);
        s.dashSpeed=Slider(80,"Dash speed",Mathf.Max(s.dashSpeed,s.speed),s.speed,85);
        s.wallPush=Slider(98,"Wall jump push",s.wallPush,0,40);
        s.capacity=Mathf.RoundToInt(Slider(116,"Stamina points",s.capacity,1,10,1,"0"));
        s.secondsPerPoint=Slider(134,"Sec per point",s.secondsPerPoint,.1f,5,.05f,"0.00");
        s.sensitivity=Slider(152,"Sensitivity",s.sensitivity,.1f,10,.05f,"0.00");
        s.fieldOfView=Slider(170,"Vertical FOV",s.fieldOfView,MovementSettings.MinFov,MovementSettings.MaxFov,1,"0' deg'");
        if(GUI.changed)
        {
            player.MovementSettings=s;
            savedUntil=0;
        }
        if(Button(new Rect(10,198,105,22),"Defaults"))
        {
            player.MovementSettings=preferences.Defaults;
            savedUntil=0;
        }
        if(Button(new Rect(119,198,105,22),Time.unscaledTime<savedUntil ? "Saved" : "Save"))
        {
            preferences.Save(player.MovementSettings);
            savedUntil=Time.unscaledTime+2;
        }
        return Button(new Rect(10,225,214,23),"Back to pause menu");
    }
}
