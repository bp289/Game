Shader "maidgame/RainDeck"
{
    Properties { _MainTex ("Steel", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 viewDir; };

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float2 p=i.worldPos.xz;
            half plate=tex2D(_MainTex,i.uv_MainTex).r;
            // Broken strips of reflected light across the wet lane and lamp rows.
            float grain=tex2D(_MainTex,p*float2(.07,.37)).r;
            float ripple=tex2D(_MainTex,p*float2(.23,1.7)+_Time.y*.028).r;
            float x=abs(p.x)+(ripple-.76)*1.1;
            float neon=exp(-abs(x-3)*1.6)*.44+exp(-abs(x-18.7)*.7);
            float strip=exp(-abs(x-2)*1.3)*exp(-abs(p.y-18)*.12);
            float wet=saturate((grain-.49)*2.1)*saturate((ripple-.45)*2.4);
            float grazing=1-saturate(normalize(i.viewDir).y);
            float3 tint=p.x<0 ? float3(.02,.68,1) : float3(1,.015,.42);
            o.Albedo=plate*float3(.245,.29,.43);
            o.Emission=(neon*tint+strip*float3(.04,.9,1))*(.11+.72*wet*grazing)
                      +wet*grazing*float3(.021,.035,.07);
            o.Metallic=.18;
            o.Smoothness=.28+.38*wet;
        }
        ENDCG
    }
    FallBack "Standard"
}
