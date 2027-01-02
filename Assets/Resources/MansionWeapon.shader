Shader "Hidden/Marquise/Weapon"
{
    Properties
    {
        _MainTex ("Player texture", 2D) = "white" {}
        [HideInInspector] _SunDepth ("Mansion sun depth", 2D) = "white" {}
        [HideInInspector] _Chambers ("Chamber palette", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _SunDepth;
            float4 _SunDepth_TexelSize;
            float4x4 _WorldToSun;
            float3 _ToSun, _SunTint;
            float _Chambers, _Highlights, _Span;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half metal : TEXCOORD2;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.texcoord.xy;
                // Same steel vertex colours and brass atlas patch as PistolPaint.
                o.metal = max(step(v.color.r * .95, v.color.b), step(.84, o.uv.x) * step(.85, o.uv.y));
                return o;
            }

            // Compare before filtering. Interpolating raw depth across a
            // doorway would leak light onto the gun behind the wall.
            float Visibility(float3 p, float2 tap)
            {
                float z = tex2Dlod(_SunDepth, float4(p.xy + tap * _SunDepth_TexelSize.xy, 0, 0)).r;
                return smoothstep(-.15, .05, (z - p.z) * _Span);
            }

            float Sunlight(float3 world)
            {
                // The viewmodel camera can project the barrel through a wall.
                // Keep its lighting samples within the player's immediate reach.
                float3 offset = world - _WorldSpaceCameraPos;
                float3 samplePos = _WorldSpaceCameraPos + offset * min(1, .45 / max(length(offset), .001));
                float3 p = mul(_WorldToSun, float4(samplePos, 1)).xyz;
                float2 f = frac(p.xy * _SunDepth_TexelSize.zw - .5);
                p.xy -= f * _SunDepth_TexelSize.xy;
                float a = lerp(Visibility(p, float2(0,0)), Visibility(p, float2(1,0)), f.x);
                float b = lerp(Visibility(p, float2(0,1)), Visibility(p, float2(1,1)), f.x);
                return lerp(a, b, f.y);
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                half3 paint = tex2D(_MainTex, i.uv).rgb;
                half metal = i.metal;
                if (_Chambers > .5)
                {
                    // The double barrel uses HunterMetal bands 0, 1 and 3.
                    half band = floor(i.uv.x * 16);
                    metal = step(3, band);
                    paint = band < 1 ? half3(.048,.037,.046) :
                            band < 2 ? half3(.12,.086,.09) : half3(.61,.65,.70);
                }

                float3 eye = normalize(_WorldSpaceCameraPos - i.world);
                float3 n = normalize(cross(ddy(i.world), ddx(i.world)));
                if (dot(n, eye) < 0) n = -n;
                float sky = saturate(.5 + .5 * n.y);
                float visible = Sunlight(i.world);
                float diffuse = saturate(dot(n, _ToSun));
                float shine = pow(saturate(dot(n, normalize(eye + _ToSun))), 18);
                float rim = pow(1 - saturate(dot(n, eye)), 3);

                // A cool sky fill keeps dark grips and sleeves legible under
                // balconies. Direct light and the glint both follow the Sun.
                half3 fill = lerp(half3(.42,.40,.51), half3(.68,.73,.88), sky);
                half3 direct = _SunTint * visible;
                half3 colour = paint * (fill + direct * (.16 + .72 * diffuse));
                half3 glint = direct * (shine * .28 + rim * .095) + fill * rim * .06;
                colour += glint * _Highlights * lerp(.12, 1, metal);
                return fixed4(saturate(colour), 1);
            }
            ENDCG
        }
    }
}
