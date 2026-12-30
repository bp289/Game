using UnityEngine;

/// <summary>Play mode workbench. Edits live on a private copy until the weapon fit is saved.</summary>
[RequireComponent(typeof(Runner))]
public sealed class WeaponLab : MonoBehaviour
{
    WeaponLayouts original, preview;
    float savedUntil;
    public bool Visible {get; private set;}

    public WeaponLayouts Initialize(WeaponLayouts source)
    {
        original=source;
        if(!preview) preview=Instantiate(source);
        Visible=true;
        return preview;
    }

    void OnDestroy() { if(preview) Destroy(preview); }

    public void Toggle()
    {
        Visible=!Visible;
        Cursor.lockState=Visible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible=Visible;
    }

    static void Fill(Rect area,Color color)
    {
        Color old=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(area,Texture2D.whiteTexture);
        GUI.color=old;
    }

    static float Slider(float y,string label,float value,float min,float max)
    {
        GUI.Label(new Rect(17,y,100,23),label);
        GUI.Label(new Rect(249,y,55,23),value.ToString("0.000"));
        return GUI.HorizontalSlider(new Rect(104,y+6,133,18),value,min,max);
    }

    void DrawSelection(WeaponInventory inventory)
    {
        var weapons=inventory.Weapons;
        var selected=inventory.EquippedWeapon;
        if(weapons.Count>3)
        {
            if(GUI.Button(new Rect(15,9,38,26),"<")) inventory.Cycle(-1,Time.time);
            if(GUI.Button(new Rect(258,9,38,26),">")) inventory.Cycle(1,Time.time);
            GUI.Box(new Rect(59,9,193,26),inventory.EquippedWeapon.Data.DisplayName);
        }
        else
        {
            var tint=GUI.backgroundColor;
            float width=287f/weapons.Count;
            for(int i=0;i<weapons.Count;i++)
            {
                GUI.backgroundColor=weapons[i]==selected ? PressHud.Brass : tint;
                if(GUI.Button(new Rect(15+i*width,9,width-6,26),(i+1)+"   "+weapons[i].Data.DisplayName))
                    inventory.EquipWeapon(i,Time.time);
            }
            GUI.backgroundColor=tint;
        }
        if(selected!=inventory.EquippedWeapon) savedUntil=0;
    }

    void OnGUI()
    {
        if(!preview) return;
        if(!Visible)
        {
            GUI.Box(new Rect(14,14,146,26),"F1   /   Weapon lab");
            return;
        }
        var inventory=GetComponent<PlayerCombat>()?.Inventory;
        if(inventory?.EquippedWeapon==null) return;
        var matrix=GUI.matrix;
        float scale=Mathf.Min(Screen.width/770f,Screen.height/460f,1.45f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(14,14,0),Quaternion.identity,Vector3.one*scale);
        Fill(new Rect(0,0,312,274),PressHud.Ink);
        Fill(new Rect(0,0,312,3),PressHud.Brass);
        DrawSelection(inventory);
        var data=inventory.EquippedWeapon.Data;
        var fit=preview.GetFit(data);
        GUI.changed=false;
        fit.size=Slider(43,"Rig size",fit.size,.8f,2.4f);
        fit.offset.x=Slider(72,"Left / right",fit.offset.x,-.24f,.16f);
        fit.offset.y=Slider(101,"Height",fit.offset.y,-.2f,.16f);
        fit.offset.z=Slider(130,"Depth",fit.offset.z,-.12f,.45f);
        fit.yaw=Slider(159,"Yaw",fit.yaw,-24,4);
        if(GUI.changed) { preview.SetFit(data,fit); savedUntil=0; }
        if(GUI.Button(new Rect(15,194,138,29),"Revert"))
        {
            preview.SetFit(data,original.GetFit(data));
            savedUntil=0;
        }
#if UNITY_EDITOR
        if(GUI.Button(new Rect(159,194,137,29),Time.unscaledTime<savedUntil?"Saved":"Save to game"))
        {
            UnityEditor.Undo.RecordObject(original,"Save weapon layout");
            original.SetFit(data,preview.GetFit(data));
            UnityEditor.EditorUtility.SetDirty(original);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(original);
            savedUntil=Time.unscaledTime+2;
        }
#endif
        if(GUI.Button(new Rect(15,233,281,30),"Test in range    /    F1")) Toggle();
        GUI.matrix=matrix;
    }
}
