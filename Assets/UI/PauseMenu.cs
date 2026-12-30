using UnityEngine;
using static PressHud;

/// <summary>Controls the pointer and game clock across the pause menu and its settings pages.</summary>
public sealed class PauseMenu
{
    enum Page { Playing, Paused, Player, WeaponSize }
    readonly PlayerSettingsMenu playerMenu=new PlayerSettingsMenu();
    Page page;
    float previousTimeScale;

    public bool Paused => page != Page.Playing;
    public bool EditingWeapon => page == Page.WeaponSize;

    public void Escape()
    {
        if(page==Page.Playing) Pause();
        else if(page==Page.Paused) Play();
        else page=Page.Paused;
    }

    void Pause()
    {
        previousTimeScale=Time.timeScale;
        Time.timeScale=0;
        page=Page.Paused;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
    }

    public void Close()
    {
        if(Paused) Time.timeScale=previousTimeScale;
        page=Page.Playing;
    }

    public void Play()
    {
        Close();
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    public void Draw(WeaponLab lab,Character player,MovementPreferences preferences)
    {
        if(Paused && Event.current.type==EventType.Repaint)
        {
            if(EditingWeapon && lab) lab.DrawBarrelGuide();
            PlayerHud.DrawCrosshair();
        }

        var previous=GUI.matrix;
        float scale=MenuScale;
        try
        {
            GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
            float right=Mathf.Round(Screen.width/scale)-9;
            bool root=page==Page.Paused;
            bool hasWeapon=lab && player.Weapons.EquippedWeapon!=null;
            if(root)
            {
                Rect(right-132,9,132,hasWeapon ? 82 : 56,Background);
                Text("PAUSED",right-120,20,1,Paper);
            }
            else Rect(right-50,9,50,30,Background);

            if(Button(new Rect(right-46,13,42,22),Paused ? "PLAY" : "PAUSE"))
            {
                if(Paused) Play();
                else Pause();
                return;
            }

            if(root)
            {
                if(Button(new Rect(right-128,39,124,22),"PLAYER SETTINGS")) page=Page.Player;
                if(hasWeapon && Button(new Rect(right-128,65,124,22),"WEAPON SIZE")) page=Page.WeaponSize;
            }
            else if(Paused)
            {
                GUI.matrix=Matrix4x4.TRS(new Vector3(9,9,0)*scale,Quaternion.identity,Vector3.one*scale);
                bool back=EditingWeapon ? !hasWeapon || lab.Draw(player.Weapons) : playerMenu.Draw(player,preferences);
                if(back) page=Page.Paused;
            }
        }
        finally { GUI.matrix=previous; }
    }
}
