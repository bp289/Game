using UnityEngine;
using static PressHud;

/// <summary>Play mode workbench. Edits live on a private copy until the weapon fit is saved.</summary>
[RequireComponent(typeof(Runner))]
public sealed class WeaponLab : MonoBehaviour
{
    WeaponLayouts original, preview;
#if UNITY_EDITOR
    float savedUntil;
#endif

    public WeaponLayouts Initialize(WeaponLayouts source)
    {
        original=source;
        if(!preview) preview=Instantiate(source);
        return preview;
    }

    void OnDestroy() { if(preview) Destroy(preview); }

    static Vector2 ToGui(Vector2 viewport) =>
        new Vector2(viewport.x*Screen.width,(1-viewport.y)*Screen.height);

    public void DrawBarrelGuide()
    {
        var view=GetComponent<PlayerCombat>()?.View;
        if(view==null || !view.TryGetBarrelGuide(out var origin,out var end)) return;
        Vector2 start=ToGui(origin), delta=ToGui(end)-start;
        float length=delta.magnitude, width=Mathf.Max(2,Scale);
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,start);
        Rect(start.x,start.y-width,length,2*width,Ink);
        Rect(start.x,start.y-width*.5f,length,width,new Color32(82,255,225,255));
        GUI.matrix=matrix;
    }

    void DrawSelection(WeaponInventory inventory)
    {
        var weapons=inventory.Weapons;
        var selected=inventory.EquippedWeapon;
        if(weapons.Count>3)
        {
            if(Button(new Rect(10,26,42,22),"Prev")) inventory.Cycle(-1,Time.time);
            if(Button(new Rect(182,26,42,22),"Next")) inventory.Cycle(1,Time.time);
            string name=inventory.EquippedWeapon.Data.DisplayName;
            Text(name,PanelWidth/2-name.Length*3,33,1,Paper);
        }
        else
        {
            float width=(PanelWidth-16)/weapons.Count;
            for(int i=0;i<weapons.Count;i++)
            {
                var area=new Rect(10+i*width,26,width-4,22);
                if(Button(area,(i+1)+" "+weapons[i].Data.DisplayName,weapons[i]==selected))
                    inventory.EquipWeapon(i,Time.time);
            }
        }
    }

    /// <summary>Draws the Weapon Size page. Returns true when Back is clicked.</summary>
    public bool Draw(WeaponInventory inventory)
    {
        if(!preview || inventory?.EquippedWeapon==null) return true;
        Rect(0,0,PanelWidth,212,Background);
        Text("WEAPON SIZE",10,11,1,Paper);
        GUI.changed=false;
        DrawSelection(inventory);
        var data=inventory.EquippedWeapon.Data;
        var fit=preview.GetFit(data);
        fit.size=Slider(55,"Weapon size",fit.size,.8f,2.4f,.001f,"0.000");
        fit.offset.x=Slider(73,"Left / right",fit.offset.x,-.24f,.16f,.001f,"0.000");
        fit.offset.y=Slider(91,"Height",fit.offset.y,-.2f,.16f,.001f,"0.000");
        fit.offset.z=Slider(109,"Depth",fit.offset.z,-.12f,.45f,.001f,"0.000");
        fit.yaw=Slider(127,"Yaw",fit.yaw,-WeaponFit.YawLimit,WeaponFit.YawLimit,.001f,"0.000");
        if(GUI.changed) preview.SetFit(data,fit);
        float revertWidth=Application.isEditor ? 105 : 214;
        if(Button(new Rect(10,152,revertWidth,22),"Revert"))
            preview.SetFit(data,original.GetFit(data));
#if UNITY_EDITOR
        if(GUI.changed) savedUntil=0;
        if(Button(new Rect(119,152,105,22),Time.unscaledTime<savedUntil ? "Saved" : "Save to game"))
        {
            UnityEditor.Undo.RecordObject(original,"Save weapon layout");
            original.SetFit(data,preview.GetFit(data));
            UnityEditor.EditorUtility.SetDirty(original);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(original);
            savedUntil=Time.unscaledTime+2;
        }
#endif
        return Button(new Rect(10,179,214,23),"Back to pause menu");
    }
}
