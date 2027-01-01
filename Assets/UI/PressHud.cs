using UnityEngine;

// Five-column glyphs, least significant bit at the top of each column.
public static class PressHud
{
    public static readonly Color Paper=new Color32(243,229,203,255);
    public static readonly Color Background=new Color32(73,47,53,255);
    public static readonly Color Ink=new Color32(45,29,33,255);
    static readonly Color Hover=new Color32(104,73,76,255);
    static GUIStyle thumb;
    const string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789./% -+abcdefghijklmnopqrstuvwxyz";
    static Texture2D type;

    static Texture2D Typeface()
    {
        string[] glyphs={
            "7E0909097E","7F49494936","3E41414122","7F4141221C","7F49494941","7F09090901",
            "3E4149497A","7F0808087F","00417F4100","2040413F01","7F08142241","7F40404040",
            "7F020C027F","7F0408107F","3E4141413E","7F09090906","3E4151215E","7F09192946",
            "4649494931","01017F0101","3F4040403F","1F2040201F","7F2018207F","6314081463",
            "0304780403","6151494543","3E5149453E","00427F4000","6251494946","2241494936",
            "1814127F10","2745454539","3E49494932","0171090503","3649494936","264949493E",
            "0060600000","2010080402","2313086462","0000000000","0808080808","08083E0808",
            "2054545478","7F48444438","3844444420","384444487F","3854545418","087E090102",
            "0C5252523E","7F08040478","00447D4000","2040443D00","7F10284400","00417F4000",
            "7C04180478","7C08040478","3844444438","7C14141408","081414187C","7C08040408",
            "4854545420","043F444020","3C4040207C","1C2040201C","3C4030403C","4428102844",
            "0C5050503C","4464544C44"
        };
        var atlas=new Texture2D(5*glyphs.Length,7,TextureFormat.RGBA32,false) {
            filterMode=FilterMode.Point, hideFlags=HideFlags.HideAndDontSave
        };
        for(int g=0;g<glyphs.Length;g++)
        for(int x=0;x<5;x++)
        {
            int bits=System.Convert.ToInt32(glyphs[g].Substring(x*2,2),16);
            for(int y=0;y<7;y++) atlas.SetPixel(5*g+x,6-y,(bits&(1<<y))!=0 ? Color.white : Color.clear);
        }
        atlas.Apply(false,true);
        return atlas;
    }

    public static float Scale => Mathf.Clamp(Mathf.Floor(Mathf.Min(Screen.width/540f,Screen.height/320f)),1,4);

    // Pause pages use the same logical pixels as the typeface, with room for the reticle.
    public const float PanelWidth=234, PlayerPanelHeight=258;
    public static float MenuScale
    {
        get
        {
            float fit=Mathf.Min(Screen.width/508f,Screen.height/(PlayerPanelHeight+18));
            // Snap to native pixels in small game views so thin glyphs remain even.
            return Mathf.Min(fit,fit<1.4f ? 1 : Mathf.Max(2,Scale));
        }
    }

    public static bool Button(Rect area,string label,bool selected=false)
    {
        bool clicked=GUI.Button(area,GUIContent.none,GUIStyle.none);
        if(Event.current.type!=EventType.Repaint) return clicked;
        bool hover=area.Contains(Event.current.mousePosition);
        bool light=selected || (hover && Input.GetMouseButton(0));
        Rect(area.x,area.y,area.width,area.height,light ? Paper : hover ? Hover : Ink);
        Text(label,area.center.x-label.Length*3,area.center.y-3.5f,1,light ? Ink : Paper);
        return clicked;
    }

    public static float Slider(float y,string label,float value,float min,float max,
        float step=.1f,string format="0.0")
    {
        const float left=102, width=72, handle=5;
        var track=new Rect(left,y,width,17);
        thumb ??= new GUIStyle { fixedWidth=handle, fixedHeight=track.height };
        float next=GUI.HorizontalSlider(track,value,min,max,GUIStyle.none,thumb);
        if(next!=value) value=Mathf.Clamp(Mathf.Round(next/step)*step,min,max);
        if(Event.current.type!=EventType.Repaint) return value;

        float x=left+Mathf.Round((width-handle)*Mathf.InverseLerp(min,max,value));
        Rect(left,y+7,width,3,Ink);
        Rect(left,y+7,x-left,3,Paper);
        Rect(x,y+3,handle,11,track.Contains(Event.current.mousePosition) ? Color.white : Paper);
        Text(label,10,y+5,1,Paper);
        string number=value.ToString(format,System.Globalization.CultureInfo.InvariantCulture);
        Text(number,PanelWidth-10-number.Length*6,y+5,1,Paper);
        return value;
    }

    public static void Rect(float x,float y,float w,float h,Color color)
    {
        if(w<=0 || Event.current.type!=EventType.Repaint) return;
        Color old=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=old;
    }

    public static void Text(string value,float x,float y,float scale,Color color)
    {
        if(Event.current.type!=EventType.Repaint) return;
        if(!type) type=Typeface();
        Color old=GUI.color;
        GUI.color=color;
        float step=1f/Alphabet.Length;
        foreach(char c in value)
        {
            int i=Alphabet.IndexOf(c);
            if(i>=0 && c!=' ')
                GUI.DrawTextureWithTexCoords(new Rect(x,y,5*scale,7*scale),type,new Rect(i*step,0,step,1));
            x+=6*scale;
        }
        GUI.color=old;
    }
}
