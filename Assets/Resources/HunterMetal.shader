Shader "maidgame/HunterMetal"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct V { float4 pos:SV_POSITION; half3 colour:COLOR0; float3 posOS:TEXCOORD0; UNITY_FOG_COORDS(1) };
            // One colour per face. Use the centre of each of 16 equal U bands.
            half3 palette(float s)
            {
                if(s<1) return half3(.048,.037,.046);
                if(s<2) return half3(.12,.086,.09);
                if(s<3) return half3(.25,.147,.118);
                if(s<4) return half3(.61,.65,.70);
                if(s<5) return half3(.88,.87,.81);
                if(s<6) return half3(.238,.244,.275);
                if(s<7) return half3(.72,.51,.25);
                if(s<8) return half3(.68,.056,.086);
                if(s<9) return half3(.39,.183,.106);
                if(s<10) return half3(.241,.104,.071);
                if(s<11) return half3(.66,.52,.51);
                if(s<12) return half3(.82,.72,.69);
                if(s<13) return half3(.37,.016,.04);
                if(s<14) return half3(.31,.04,.067);
                if(s<15) return half3(.119,.098,.134);
                return half3(.85,.79,.66);
            }
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.posOS=v.vertex.xyz;
                half3 n=normalize(mul((float3x3)UNITY_MATRIX_IT_MV,v.normal));
                float s=floor(v.texcoord.x*16);
                half light=.82+.30*n.y-.16*n.x;
                half3 c=palette(s)*light;
                if(s>=3 && s<=6)
                {
                    half shine=saturate(dot(n,half3(-.4,.6,.69)));
                    c+=.28*step(.85,shine)+.12*step(.98,shine);
                    c*=1-.2*step(.64,-n.y);
                }
                o.colour=c;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(V i):SV_Target
            {
                float3 pixel=floor(i.posOS*255);
                float grain=frac(dot(pixel,float3(.687,.438,.243)));
                fixed4 colour=fixed4(i.colour*(.935+.105*grain),1);
                UNITY_APPLY_FOG(i.fogCoord,colour);
                return colour;
            }
            ENDCG
        }
    }
}
