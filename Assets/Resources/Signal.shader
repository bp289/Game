Shader "maidgame/Signal"
{
    Properties { _Color ("Ink",Color) = (1,1,1,1) }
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
            struct Signal { float4 pos:SV_POSITION; UNITY_FOG_COORDS(0) };
            fixed4 _Color;
            Signal vert(float4 vertex:POSITION)
            {
                Signal o;
                o.pos=UnityObjectToClipPos(vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(Signal i):SV_Target
            {
                fixed4 c=_Color;
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
}
