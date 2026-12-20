using UnityEngine;

// A two-metre repeat, with distinct mortar courses, seams and bolt heads.
public static class YardFinish
{
    public enum Pattern { Brick, Steel, Hazard }

    public static Texture2D Tile(Pattern pattern)
    {
        const int n=64;
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true) {
            name=pattern.ToString(), filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Repeat
        };
        var random=new System.Random(713);
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            float value=.84f;
            if(pattern==Pattern.Brick)
            {
                int u=(x+(y/8%2)*8)%16, v=y%8;
                value=.67f+.23f*Mathf.PerlinNoise((x-u)*.47f,(y-v)*.39f);
                if(u==0 || v==0) value=.33f;
                else if(v==7) value+=.14f;
            }
            else if(pattern==Pattern.Steel)
            {
                int u=x%32, v=y%32;
                if(u==0 || v==0) value=.34f;
                else if(u==1 || v==31) value=.99f;
                else if((u==3 || u==29) && (v==3 || v==29)) value=.24f;
                else if((u+v)%8==0) value-=.08f;
            }
            else if((x+y)%16<8) value=.14f;
            value+=.25f*((float)random.NextDouble()-.5f)+.32f*(Mathf.PerlinNoise(x*.14f,y*.14f)-.5f);
            pixels[x+y*n]=new Color(value,value,value,1);
        }
        map.SetPixels32(pixels);
        map.Apply(true,true);
        return map;
    }
}
