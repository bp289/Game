Shader "maidgame/FurnaceSky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Sky { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            Sky vert(float4 vertex:POSITION)
            {
                Sky o;
                o.pos=UnityObjectToClipPos(vertex);
                o.ray=vertex.xyz;
                return o;
            }
            float hash(float2 p) {
                float3 q=frac(float3(p.xyx)*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p) {
                float2 b=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(b),hash(b+float2(1,0)),f.x),
                            lerp(hash(b+float2(0,1)),hash(b+1),f.x),f.y);
            }
            fixed4 frag(Sky i):SV_Target
            {
                float3 d=normalize(i.ray);
                float h=saturate(d.y);
                float3 sky=lerp(float3(.235,.125,.176),float3(.07,.076,.153),smoothstep(0,.31,h));
                sky=lerp(sky,float3(.013,.017,.054),smoothstep(.22,.84,h));
                float stars=hash(floor(d.xz*330/(1+h)));
                sky+=step(.997,stars)*smoothstep(.07,.4,h)*.49;
                float3 moon=normalize(float3(-.44,.41,1));
                float radius=distance(d,moon);
                float2 rock=(d.xy-moon.xy)*47;
                float dust=noise(rock)*.12+noise(rock*3.2)*.085;
                sky+=float3(.52,.36,.29)*exp(-radius*10);
                sky=lerp(sky,float3(1,.94,.81)-dust,1-smoothstep(.094,.096,radius));
                float2 p=d.xz/(h+.12)*float2(1.45,4.6)+_Time.y*float2(.007,.001);
                float cloud=noise(p)*.64+noise(p*3)*.25+noise(p*8)*.11;
                float3 mist=float3(.045,.041,.092)+float3(.38,.24,.21)*exp(-radius*6);
                sky=lerp(sky,mist,smoothstep(.48,.76,cloud)*.87*smoothstep(.01,.20,h));
                sky=lerp(sky,float3(.038,.028,.064),smoothstep(0,.23,-d.y));
                return fixed4(sky,1);
            }
            ENDCG
        }
    }
}
