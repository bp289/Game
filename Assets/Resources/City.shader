Shader "maidgame/City"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct City { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            City vert(float4 vertex:POSITION)
            {
                City o;
                o.pos=UnityObjectToClipPos(vertex);
                o.world=mul(unity_ObjectToWorld,vertex).xyz;
                return o;
            }
            float hash(float2 p) {return frac(sin(dot(p,float2(25.17,89.6)))*953.27);}
            fixed4 frag(City i):SV_Target
            {
                float2 uv=float2(i.world.x+i.world.z,i.world.y)*float2(.72,.46);
                float2 cell=floor(uv);
                float2 f=frac(uv);
                float panel=step(.19,f.x)*step(.18,f.y)*step(f.y,.62);
                float lights=step(.72,hash(cell))*panel;
                float3 tint=lerp(float3(.13,.64,.99),float3(.99,.13,.54),step(.62,hash(floor(cell/6))));
                float3 c=float3(.025,.034,.091)+lights*tint*.62;
                c+=.05*step(.985,f.x);
                float mist=saturate(distance(i.world,_WorldSpaceCameraPos)*.0055+.24-i.world.y*.008);
                return fixed4(lerp(c,float3(.16,.13,.34),mist),1);
            }
            ENDCG
        }
    }
}
