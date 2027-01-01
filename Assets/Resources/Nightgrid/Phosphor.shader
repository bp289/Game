Shader "maidgame/Phosphor"
{
    Properties { _Accent ("Weapon trim",Color) = (0,1,1,1) }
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
            half4 _Accent;
            struct Panel
            {
                float4 pos:SV_POSITION;
                half4 colour:COLOR0;
                float height:TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Panel vert(appdata_base v)
            {
                Panel o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.height=mul(unity_ObjectToWorld,v.vertex).y;
                // Each island in the mesh uses one of eight horizontal palette slots.
                float slot=floor(v.texcoord.x*8);
                half3 n=UnityObjectToWorldNormal(v.normal);
                half light=.83+.42*n.y+.22*n.x;
                float3 ray=normalize(WorldSpaceViewDir(v.vertex));
                half rim=pow(saturate(1-abs(dot(n,ray))),3);
                half3 c=half3(.037,.041,.093);
                if(slot==1) c=half3(.125,.155,.27)*light;
                if(slot==2) c=half3(.36,.42,.59)*light;
                if(slot==3) c=half3(.025,.98,1);
                if(slot==4) c=half3(1,.064,.39);
                if(slot==5) c=half3(.77,.93,1);
                if(slot==6) c=half3(1,.46,.08);
                if(slot==7) c=_Accent.rgb;
                if(slot<3) c+=rim*half3(.057,.093,.17);
                o.colour=half4(c,step(3,slot));
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(Panel i):SV_Target
            {
                float pulse=.92+.08*sin(i.height*6-_Time.y*3);
                fixed4 c=fixed4(i.colour.rgb*lerp(1,pulse,i.colour.a),1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
}
