Shader "Hidden/Marquise/Mansion Lighting"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _SunDepth, _Lighting;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _MainTex_TexelSize, _Lighting_TexelSize, _SunDepth_TexelSize;
        float4x4 _WorldToSun, _EyeToWorld;
        float3 _ToSun, _SunTint;
        float2 _Frustum;
        float4 _Strength;
        float _Span;

        float2 DepthUV(float2 uv)
        {
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
            #endif
            return uv;
        }

        float EyeDepth(float2 uv)
        {
            return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
        }

        float3 ViewPoint(float2 uv)
        {
            return float3((uv * 2 - 1) * _Frustum, 1) * EyeDepth(uv);
        }
        ENDCG

        // Store the distance to the first surface along each ray of sunlight.
        Pass
        {
            ZTest LEqual ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            struct Varyings { float4 pos : SV_POSITION; float depth : TEXCOORD0; };
            Varyings vert(float4 position : POSITION)
            {
                Varyings o;
                float3 uvw = mul(_WorldToSun, mul(unity_ObjectToWorld, position)).xyz;
                o.depth = uvw.z;
                o.pos = float4(uvw.xy * 2 - 1, uvw.z, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y *= -1;
                #endif
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = 1 - uvw.z;
                #else
                o.pos.z = lerp(UNITY_NEAR_CLIP_VALUE, 1, uvw.z);
                #endif
                return o;
            }
            float frag(Varyings i) : SV_Target { return i.depth; }
            ENDCG
        }

        ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment lighting
            #pragma target 3.0

            // Pick the same side of an edge as the centre, avoiding false
            // normals on silhouettes when reconstructing from camera depth.
            float3 TangentAt(float2 uv, float2 delta, float3 p)
            {
                float3 a = ViewPoint(uv + delta) - p;
                float3 b = p - ViewPoint(uv - delta);
                return abs(a.z) < abs(b.z) ? a : b;
            }

            float Occlusion(float2 uv, float3 p, float3 normal, float radius)
            {
                float3 v = ViewPoint(saturate(uv)) - p;
                float d2 = max(1e-6, dot(v, v));
                float facing = saturate(dot(v, normal) * rsqrt(d2) - .065);
                return facing * saturate(1 - d2 / (radius * radius));
            }

            float4 lighting(v2f_img i) : SV_Target
            {
                float2 uv = DepthUV(i.uv);
                float3 p = ViewPoint(uv);
                if (Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv)) > .98) return float4(0,0,0,p.z);
                float2 pixel = abs(_MainTex_TexelSize.xy);
                float3 right = TangentAt(uv, float2(pixel.x, 0), p);
                float3 up = TangentAt(uv, float2(0, pixel.y), p);
                float3 n = cross(up, right);
                n *= rsqrt(max(1e-20, dot(n, n)));

                // Two radii keep both narrow joins and broad wall shadows.
                float radius = clamp(.9 + .15 * p.z, 1.25, 5.5);
                float2 stepUV = min(.16, radius / (2 * p.z * _Frustum.y)) * pixel / pixel.y;
                float2 angle = float2(.9808, .1951);
                float occ = 0;
                [unroll] for (int s = 0; s < 8; ++s)
                {
                    float2 offset = angle * stepUV;
                    float near = Occlusion(uv + offset * .15, p, n, radius * .62);
                    float far = Occlusion(uv + offset * .62, p, n, radius);
                    occ += max(near, far * .82);
                    angle = float2(angle.x - angle.y, angle.x + angle.y) * .707107;
                }
                occ = saturate(occ * .235);

                float3 world = mul(_EyeToWorld, float4(p, 1)).xyz;
                float3 eye = _EyeToWorld._m03_m13_m23;
                float3 ray = normalize(world - eye);
                float3 worldNormal = mul((float3x3)_EyeToWorld, n);
                float3 sunPos = mul(_WorldToSun, float4(world,1)).xyz;
                float facing = saturate(dot(worldNormal, _ToSun));
                float exposed = 0;
                // Use a small filtered footprint for the highlight edge.
                [unroll] for (int k = 0; k < 4; ++k)
                {
                    float2 tap = float2(k % 2, k / 2) - .5;
                    float gap = tex2Dlod(_SunDepth, float4(sunPos.xy + tap * _SunDepth_TexelSize.xy, 0, 0)).r - sunPos.z;
                    exposed += smoothstep(-.72, -.12, gap * _Span) * facing * .25;
                }
                float3 halfway = normalize(_ToSun - ray);
                float spec = pow(saturate(dot(worldNormal, halfway)), 24);
                float grazing = pow(1 - saturate(dot(worldNormal, -ray)), 4);
                float sheen = exposed * (.29 + .96 * spec + .38 * grazing);

                // Integrate visibility through the air, stopping at the
                // actual surface. A fixed screen pattern avoids time shimmer.
                float dist = min(length(world - eye), 84);
                float3 start = mul(_WorldToSun, float4(eye,1)).xyz;
                float3 stride = mul((float3x3)_WorldToSun, ray) * (dist / 24);
                float noise = frac(52.982 * frac(dot(i.pos.xy, float2(.06711, .00584))));
                float3 q = start + stride * noise;
                float lit = 0;
                [loop] for (int j = 0; j < 24; ++j)
                {
                    float z = tex2Dlod(_SunDepth, float4(q.xy, 0, 0)).r;
                    lit += step(q.z, z);
                    q += stride;
                }
                float phase = .84 + 1.45 * pow(saturate(dot(ray, _ToSun)), 4);
                return float4(occ, (1 - exp2(-lit * dist * .0015)) * phase, sheen, p.z);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment composite
            #pragma target 3.0

            // A depth-aware tent filter keeps blurred shade off foreground edges.
            float4 GatherLight(float2 uv, float2 offset, float depth)
            {
                float4 data = tex2D(_Lighting, uv + offset * _Lighting_TexelSize.xy);
                float delta = (data.w - depth) / (.055 + depth * .035);
                float weight = rcp((1 + delta*delta) * (1 + dot(offset, offset)));
                return float4(data.xyz * weight, weight);
            }
            float4 composite(v2f_img i) : SV_Target
            {
                float4 source = tex2D(_MainTex, i.uv);
                float2 uv = DepthUV(i.uv);
                float z = EyeDepth(uv);
                if (Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv)) > .98) return source;

                float4 accum = 0;
                [unroll] for (int y = -1; y <= 1; ++y)
                    [unroll] for (int x = -1; x <= 1; ++x)
                        accum += GatherLight(i.uv, float2(x,y), z);
                float3 light = accum.xyz / max(accum.w, .001);
                float distance = length(float3((uv * 2 - 1) * _Frustum, 1)) * z;

                // Tint occluded surfaces indigo. Sunlit stone keeps its warm
                // pigment, with a pale glint towards grazing angles.
                float3 c = source.rgb;
                float sun = saturate(light.z * 4.5 * _Strength.w * saturate(_SunTint.b * 2));
                float luma = dot(c, float3(.25,.65,.1));
                c = lerp(luma, c, .93);
                c *= lerp(float3(.68,.69,.855), float3(1.18,1.045,.94), sun);
                c += _SunTint * light.z * _Strength.w * (.10 + .20 * luma);
                c += float3(.016,.012,.019) * (1 - sun);
                c *= 1 - saturate(light.x * _Strength.x) * float3(.76,.73,.62);

                float fog = 1 - exp2(-.008 * _Strength.z * max(0, distance - 4));
                c = lerp(c, float3(.145,.143,.242), fog * .83);
                c += _SunTint * float3(.92,.91,.94) * (.32 * _Strength.y * light.y);
                // Leave headroom for RetroPrint's glow on the bright ramps.
                float peak = max(c.r, max(c.g, c.b));
                float shoulder = .59 + .31 * (1 - exp(-max(0, peak - .59) / .31));
                c *= min(1, shoulder / max(.001, peak));
                return float4(c, source.a);
            }
            ENDCG
        }
    }
}
