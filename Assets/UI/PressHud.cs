using UnityEngine;

// Five-column glyphs, least significant bit at the top of each column.
public static class PressHud
{
    public static readonly Color Paper=new Color32(243,229,203,255);
    public static readonly Color Silver=new Color32(207,211,223,255);
    public static readonly Color Heat=new Color32(243,86,79,255);
    public static readonly Color Ink=new Color32(18,12,19,231);
    public static readonly Color Track=new Color32(73,47,53,255);
    public static readonly Color Brass=new Color32(191,151,95,255);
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

    /// <summary>Dark inset with brass corners and a small red lozenge.</summary>
    public static void Frame(float x,float y,float width,float height,float s)
    {
        Rect(x,y,width,height,Ink);
        for(int i=0;i<2;i++)
        {
            float top=y+i*(height-s);
            Rect(x+3*s,top,width-6*s,s,Track);
            for(int j=0;j<2;j++)
            {
                Rect(x+j*(width-12*s),top,12*s,s,Brass);
                Rect(x+j*(width-s),y+i*(height-6*s),s,6*s,Brass);
            }
            Rect(x+width*.5f-2*s,top,4*s,s,Heat);
            Rect(x+width*.5f-s,top-s,2*s,3*s,Heat);
        }
    }

    public static void Rect(float x,float y,float w,float h,Color color)
    {
        if(w<=0) return;
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    public static void Text(string value,float x,float y,float scale,Color color)
    {
        if(!type) type=Typeface();
        GUI.color=color;
        float step=1f/Alphabet.Length;
        foreach(char c in value)
        {
            int i=Alphabet.IndexOf(c);
            if(i>=0 && c!=' ')
                GUI.DrawTextureWithTexCoords(new Rect(x,y,5*scale,7*scale),type,new Rect(i*step,0,step,1));
            x+=6*scale;
        }
        GUI.color=Color.white;
    }
}
