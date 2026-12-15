Shader "Gridflare/NightSky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.015, 0.025, 0.08, 1)
        _HorizonColor ("Horizon", Color) = (0.14, 0.08, 0.26, 1)
        _GroundColor ("Below Horizon", Color) = (0.02, 0.025, 0.04, 1)
        _HorizonGlow ("Horizon Glow", Color) = (0.6, 0.16, 0.5, 1)
        _MoonColor ("Moon", Color) = (1, 0.93, 0.78, 1)
        _MoonDirection ("Moon Direction", Vector) = (0.35, 0.42, 0.84, 0)
        _MoonSize ("Moon Size", Range(0.005, 0.1)) = 0.035
        _MoonGlow ("Moon Glow", Range(0, 2)) = 0.6
        _StarDensity ("Star Density", Range(50, 600)) = 280
        _StarBrightness ("Star Brightness", Range(0, 4)) = 1.6
        _BandColor ("Milky Band", Color) = (0.32, 0.35, 0.55, 1)
        _BandStrength ("Milky Band Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _ZenithColor, _HorizonColor, _GroundColor, _HorizonGlow, _MoonColor, _BandColor;
            float4 _MoonDirection;
            float _MoonSize, _MoonGlow, _StarDensity, _StarBrightness, _BandStrength;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float noise3(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = hash31(i), n100 = hash31(i + float3(1,0,0));
                float n010 = hash31(i + float3(0,1,0)), n110 = hash31(i + float3(1,1,0));
                float n001 = hash31(i + float3(0,0,1)), n101 = hash31(i + float3(1,0,1));
                float n011 = hash31(i + float3(0,1,1)), n111 = hash31(i + float3(1,1,1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float stars(float3 dir)
            {
                float3 p = dir * _StarDensity;
                float3 cell = floor(p);
                float h = hash31(cell);
                if (h < 0.965) return 0.0;

                float3 center = cell + 0.5 + (float3(hash31(cell + 1.7), hash31(cell + 3.1), hash31(cell + 5.3)) - 0.5) * 0.6;
                float d = length(p - center);
                float size = lerp(0.08, 0.22, frac(h * 37.0));
                float twinkle = 0.65 + 0.35 * sin(_Time.y * lerp(1.0, 3.5, frac(h * 91.0)) + h * 60.0);
                return smoothstep(size, 0.0, d) * twinkle;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float up = dir.y;

                float3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, saturate(pow(max(up, 0.0), 0.55)));
                sky += _HorizonGlow.rgb * exp(-abs(up) * 9.0) * 0.6;
                sky = lerp(_GroundColor.rgb, sky, smoothstep(-0.08, 0.02, up));

                float3 bandAxis = normalize(float3(0.4, 0.15, -0.9));
                float band = exp(-pow(dot(dir, bandAxis) * 3.2, 2.0));
                float clouds = noise3(dir * 6.0) * 0.6 + noise3(dir * 14.0) * 0.4;
                sky += _BandColor.rgb * band * clouds * _BandStrength * smoothstep(0.0, 0.25, up);

                float starMask = smoothstep(0.02, 0.2, up);
                sky += stars(dir) * _StarBrightness * starMask * (1.0 + band * 1.5);

                float3 moonDir = normalize(_MoonDirection.xyz);
                float cosAngle = dot(dir, moonDir);
                float angle = acos(saturate(cosAngle));
                float disc = smoothstep(_MoonSize, _MoonSize * 0.85, angle);
                float crater = noise3(dir * 160.0) * 0.18 + noise3(dir * 60.0) * 0.12;
                float glow = exp(-angle * 9.0) * _MoonGlow + exp(-angle * 40.0) * 0.5;
                sky += _MoonColor.rgb * glow * 0.5;
                sky = lerp(sky, _MoonColor.rgb * (1.0 - crater), disc);

                return fixed4(sky, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
