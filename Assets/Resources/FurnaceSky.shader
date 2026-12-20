Shader "Slipway/FurnaceSky"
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
                float3 sky=lerp(float3(.24,.105,.46),float3(.048,.065,.165),smoothstep(0,.46,h));
                sky=lerp(sky,float3(.009,.014,.048),smoothstep(.4,.86,h));
                float radius=distance(d,normalize(float3(-.27,.52,1)));
                sky+=float3(.22,.23,.78)*exp(-radius*8);
                sky=lerp(sky,float3(.7,.88,1),1-smoothstep(.078,.080,radius));
                float2 p=d.xz/(h+.08)*float2(1.2,3.8)+_Time.y*.009;
                float cloud=noise(p)*.65+noise(p*3)*.24+noise(p*8)*.11;
                sky=lerp(sky,float3(.026,.018,.088),smoothstep(.46,.77,cloud)*.77*smoothstep(.02,.22,h));
                sky+=step(.998,hash(floor(d.xz*280)))*smoothstep(.48,.8,h)*.42;
                return fixed4(sky,1);
            }
            ENDCG
        }
    }
}
