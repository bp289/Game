Shader "maidgame/Print"
{
    Properties { _MainTex ("Frame", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // Soft halo around moonlight and bright highlights.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bright
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 bright(v2f_img i):SV_Target
            {
                float3 c=tex2D(_MainTex,i.uv).rgb;
                return fixed4(c*smoothstep(.48,.9,max(c.r,max(c.g,c.b))),1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float2 _Axis;
            fixed4 blur(v2f_img i):SV_Target
            {
                float2 d=_MainTex_TexelSize.xy*_Axis;
                float4 c=tex2D(_MainTex,i.uv)*.228;
                c+=(tex2D(_MainTex,i.uv+d*1.385)+tex2D(_MainTex,i.uv-d*1.385))*.316;
                c+=(tex2D(_MainTex,i.uv+d*3.23)+tex2D(_MainTex,i.uv-d*3.23))*.07;
                return c;
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _Glow;
            float _Lines, _BloodRush;
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 size=_MainTex_TexelSize.zw;
                float2 grid=round(size*min(1,_Lines/size.y));
                float2 pixel=floor(i.uv*grid);
                float2 uv=(pixel+.5)/grid;
                float3 c=tex2D(_MainTex,uv).rgb;
                c+=tex2D(_Glow,uv).rgb*.24;
                float2 edge=uv*2-1;
                c=saturate((c-.20)*1.045+.20)*(1-.18*dot(edge,edge));
                c=lerp(c,float3(.49,.026,.053),.46*_BloodRush*smoothstep(.50,1.55,dot(edge,edge)));
                // Ordered dithering, anchored to the game pixels rather than the window.
                float2 parity=fmod(pixel,2);
                float threshold=(parity.x*2+parity.y*3-4*parity.x*parity.y+.5)*.25;
                return fixed4(floor(c*31+threshold)/31,1);
            }
            ENDCG
        }
    }
}
