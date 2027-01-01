using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Batch regression for the real pause controls, isolated from the open scene and preferences.</summary>
public static class PauseMenuChecks
{
    static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Run PauseMenuChecks.Run in batch mode.");
        var root=new GameObject("Player");
        var layouts=Resources.Load<WeaponLayouts>("WeaponLayouts");
        var surface=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        var previous=RenderTexture.active;
        var menu=new PauseMenu();
        var lab=root.AddComponent<WeaponLab>();
        var preview=lab.Initialize(layouts);
        var defaults=new MovementSettings { speed=18, jumpSpeed=13, gravity=35, dashSpeed=42, capacity=3,
            wallPush=14, secondsPerPoint=1.25f, sensitivity=2, fieldOfView=105, groundAcceleration=162, friction=5.5f };
        var preferences=new MovementPreferences(defaults,"maidgame.Check."+Guid.NewGuid().ToString("N")+".");
        var eye=new GameObject("View").AddComponent<Camera>();
        eye.transform.SetParent(root.transform,false);
        var player=new CharacterFactory().Create(root.GetComponent<CharacterController>(),eye,defaults);
        Check(eye.fieldOfView==defaults.fieldOfView,"Initial FOV ignored.");
        var gun=player.Weapons.EquippedWeapon;
        float scale=PressHud.MenuScale, right=Mathf.Round(Screen.width/scale)-9;

        // A batch editor has no Game window. Give each event a real IMGUI context.
        const BindingFlags flags=BindingFlags.Static | BindingFlags.NonPublic;
        var stateType=typeof(GUIUtility).Assembly.GetType("UnityEngine.ObjectGUIState",true);
        using var state=(IDisposable)Activator.CreateInstance(stateType,true);
        var begin=typeof(GUIUtility).GetMethod("BeginContainer",flags);
        var end=typeof(GUIUtility).GetMethod("EndContainer",flags);
        void Draw(EventType type,Vector2 position)
        {
            begin.Invoke(null,new object[] { state });
            try
            {
                Event.current=new Event { type=type, button=0 };
                // In batch mode the native pointer is at the origin. Place the requested point under it.
                GUI.BeginClip(new Rect(-position,new Vector2(Screen.width,Screen.height)));
                try
                {
                    menu.Draw(lab,player,preferences);
                    if(type==EventType.MouseDown) Check(Event.current.type==EventType.Used,"Click missed "+position);
                }
                finally { GUI.EndClip(); }
            }
            finally { end.Invoke(null,null); }
        }
        void Click(float x,float y)
        {
            Draw(EventType.MouseDown,new Vector2(x,y));
            Draw(EventType.MouseUp,new Vector2(x,y));
        }
        void Capture(string name)
        {
            GL.Clear(true,true,new Color(.15f,.16f,.2f));
            Draw(EventType.Repaint,Vector2.zero);
            var pixels=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);
            File.WriteAllBytes("Logs/"+name+".png",pixels.EncodeToPNG());
            Object.DestroyImmediate(pixels);
        }

        RenderTexture.active=surface;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,surface.width,surface.height,0);
        try
        {
            menu.Escape();
            Check(menu.Paused && Time.timeScale==0,"Escape did not pause the game.");
            Capture("Pause");
            Click(right-66,50);
            Capture("Player");
            Click(138,43);
            Click(178,61);
            var changed=player.MovementSettings;
            Check(changed.speed<18 && changed.jumpSpeed>13,"Player sliders did not update movement.");
            Check(player.Weapons.EquippedWeapon==gun,"Changing movement replaced the weapon.");
            Check(Mathf.Approximately(StrafeMotor.Step(Vector3.zero,Vector3.forward,true,changed,.25f).z,changed.speed),
                "Run speed ignored.");
            Click(right-25,24);
            Check(!menu.Paused,"Play did not resume from the player settings.");
            player.Tick(new PlayerInput { Jump=true },.02f);
            Check(Mathf.Abs(root.transform.position.y-changed.jumpSpeed*.02f)<.001f,
                $"Jump moved {root.transform.position.y} m instead of {changed.jumpSpeed*.02f} m.");
            menu.Escape();
            Click(right-66,50);
            Click(112,133);
            Check(player.Status.Capacity==1 && player.Status.Stamina==1,"Stamina exceeds reduced capacity.");
            Click(160,79);
            Click(160,97);
            Click(160,115);
            Click(160,151);
            Click(160,169);
            Click(112,187);
            Check(eye.fieldOfView==MovementSettings.MinFov,"Minimum FOV did not preview while paused.");
            Click(182,187);
            Check(eye.fieldOfView==MovementSettings.MaxFov,"Maximum FOV did not preview while paused.");
            Click(140,187);
            changed=player.MovementSettings;
            Check(changed.fieldOfView!=defaults.fieldOfView && changed.fieldOfView==eye.fieldOfView &&
                changed.fieldOfView==Mathf.Round(changed.fieldOfView),"FOV did not apply in whole degrees.");
            Check(changed.gravity!=defaults.gravity && changed.dashSpeed!=defaults.dashSpeed &&
                changed.wallPush!=defaults.wallPush && changed.secondsPerPoint!=defaults.secondsPerPoint &&
                changed.sensitivity!=defaults.sensitivity,"A player control did not update.");
            Check(preferences.Load().Equals(defaults),"Changes persisted without Save.");
            Click(176,217);
            Check(preferences.Load().Equals(changed),"Saved movement could not be reloaded.");
            Click(70,217);
            Check(eye.fieldOfView==defaults.fieldOfView,"Defaults did not restore the camera.");
            Check(player.MovementSettings.Equals(defaults) && player.Status.Stamina==1,"Defaults changed player state.");
            player.MovementSettings=preferences.Load();
            Check(eye.fieldOfView==changed.fieldOfView,"Loading the saved FOV did not update the view.");
            Click(70,217);
            Click(176,217);
            Check(preferences.Load().Equals(defaults),"Saved defaults did not clear movement overrides.");
            menu.Escape();
            Check(menu.Paused,"Escape resumed from settings.");
            Click(right-66,76);
            Check(menu.EditingWeapon,"Weapon size navigation failed.");
            Click(112,144);
            Check(preview.GetFit(gun.Data).yaw==-WeaponFit.YawLimit,"Weapon slider did not reach its limit.");
            Capture("WeaponSize");
            Click(118,198);
            Check(menu.Paused && !menu.EditingWeapon,"Back failed.");
            Click(right-25,24);
            Check(!menu.Paused && Time.timeScale>0,"Play failed.");
            player.MovementSettings=changed;
            player.Tick(new PlayerInput { Dash=true },.02f);
            Check(eye.fieldOfView>changed.fieldOfView,"Dash did not widen the selected FOV.");
            for(int i=0;i<50;i++) player.Tick(default,.02f);
            Check(Mathf.Abs(eye.fieldOfView-changed.fieldOfView)<.01f,"Dash did not return to the selected FOV.");
            Debug.Log("Pause menu checks passed.");
        }
        finally
        {
            preferences.Save(defaults);
            menu.Close();
            GL.PopMatrix();
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(surface);
            Object.DestroyImmediate(preview);
            Object.DestroyImmediate(root);
        }
    }
}
