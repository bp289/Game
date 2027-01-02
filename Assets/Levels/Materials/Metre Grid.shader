Shader "maidgame/Metre Grid"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Surface texture", 2D) = "white" {}
        [Normal] [NoScaleOffset] _BumpMap ("Normal map", 2D) = "bump" {}
        _BumpScale ("Normal strength", Range(0, 1)) = 0
        [ToggleUI] _FullColor ("Use texture colours", Float) = 0
        _TileSize ("Metres per repeat", Range(0.1, 16)) = 1
        _Color ("Top", Color) = (0.45, 0.55, 0.65, 1)
        _SideColor ("Sides", Color) = (0.32, 0.4, 0.48, 1)
        _Ink ("Markings", Color) = (0.9, 0.95, 1, 1)
        _Datum ("Floor elevation", Float) = 0.25
        [ToggleUI] _Round ("Wrap curved sides around pivot", Float) = 0
        _DepthBias ("Depth bias for overlapping decks", Range(-0.1, 0.1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Offset [_DepthBias], 0
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        half _BumpScale;
        half4 _Color, _SideColor, _Ink;
        float _Datum, _Round, _FullColor, _TileSize;

        struct Input
        {
            float3 worldPos;
            float3 projectionNormal;
            float4 cylinder;
        };

        void vert(inout appdata_full v, out Input data)
        {
            UNITY_INITIALIZE_OUTPUT(Input, data);
            // Match the world projection even on meshes without UV tangents.
            // U follows the wall or deck, V points up the wall or along +Z.
            float3 n = UnityObjectToWorldNormal(v.normal);
            data.projectionNormal = n;
            float3 axis = abs(n.y) < 0.65 ? float3(0,1,0) : float3(0,0,1);
            float direction = n.y <= -0.65 ? -1 : 1;
            float3 tangent = cross(n, axis) * direction;
            v.tangent.xyz = normalize(mul((float3x3)unity_WorldToObject, tangent));
            v.tangent.w = -direction * unity_WorldTransformParams.w;
            if (_Round > 0.5)
            {
                float2 radial = mul((float3x3)unity_ObjectToWorld, v.vertex.xyz).xz;
                float2 normal = n.xz;
                // Only wrap faces whose vertices all point radially. The cut ends
                // of the ramps and the flat passage walls still need planar UVs.
                float radius = length(radial);
                float facing = dot(radial, normal);
                // Use the radius at the rim, not the shorter distance inside a facet.
                if (abs(facing) > 0.98 * radius)
                    data.cylinder = float4(radial, sign(facing), max(1.0, round(radius * UNITY_TWO_PI / _TileSize)));
            }
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 p = IN.worldPos;
            float3 n = normalize(IN.projectionNormal);
            // Keep horizontal distances continuous across slopes, jumps and landings.
            float2 uv = p.xz / _TileSize;
            if (abs(n.y) < 0.65)
            {
                float2 tangent = normalize(float2(-n.z, n.x));
                float u = dot(p.xz, tangent) / _TileSize;
                if (abs(IN.cylinder.z) > 0.999)
                {
                    // Fit a whole number of repeats around each cylindrical face.
                    float2 radial = IN.cylinder.xy;
                    float turns = atan2(radial.y, radial.x) / UNITY_TWO_PI;
                    u = turns * IN.cylinder.w * sign(IN.cylinder.z);
                }
                uv = float2(u, (p.y - _Datum) / _TileSize);
            }

            half3 paint = tex2D(_MainTex, uv).rgb;
            if (_FullColor < 0.5)
            {
                // The single-channel blockout grid stores grey lines on white.
                half mask = saturate((1.0 - paint.r) * 3.15);
                half3 surfaceTint = n.y > 0.65 ? _Color.rgb : _SideColor.rgb;
                paint = lerp(surfaceTint, _Ink.rgb, mask);
            }
            if (n.y < -0.65) paint *= 0.72;
            o.Albedo = paint * 0.78;
            o.Emission = paint * 0.32;
            o.Normal = half3(0, 0, 1);
            if (_BumpScale > 0)
            {
                half3 bevel = UnpackNormal(tex2D(_BumpMap, uv));
                o.Normal = normalize(lerp(o.Normal, bevel, _BumpScale));
                // Let upward bevels catch a little sky fill in shaded rooms.
                if (abs(n.y) < 0.65)
                    o.Emission += paint * (0.12 * o.Normal.y);
            }
        }
        ENDCG
    }
    FallBack "Diffuse"
}
