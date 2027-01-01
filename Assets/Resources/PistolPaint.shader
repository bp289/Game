Shader "maidgame/PistolPaint"
{
    Properties
    {
        _MainTex ("Player texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 view : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half metal : TEXCOORD2;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.view = UnityObjectToViewPos(v.vertex);
                o.uv = v.texcoord.xy;
                // The original cool vertex colors identify steel. Brass is the
                // only warm metal and has its own corner of the atlas.
                o.metal = max(step(v.color.r*.95, v.color.b),
                              step(.84, o.uv.x)*step(.85, o.uv.y));
                return o;
            }

            fixed4 frag(Varyings i):SV_Target
            {
                half3 paint = tex2D(_MainTex,i.uv).rgb;
                float3 normal = normalize(cross(ddy(i.view),ddx(i.view)));
                float3 eye = normalize(-i.view);
                if (dot(normal,eye)<0) normal = -normal;
                half3 light = normalize(half3(-.45,.78,.43));
                half key = saturate(dot(normal,light));
                half spec = pow(saturate(dot(normal,normalize(light+eye))),18);
                half rim = pow(1-saturate(dot(normal,eye)),3);
                half3 base = paint * (half3(.73,.72,.74)+key*half3(.42,.44,.46));
                half highlight = (spec*.13+rim*.065)*lerp(.12,1.,i.metal);
                return fixed4(saturate(base+highlight),1);
            }
            ENDCG
        }
    }
}
