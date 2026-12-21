Shader "Gridflare/Comic"
{
    Properties
    {
        _Ink ("Ink", Color) = (0.078, 0.063, 0.094, 1)
        _Bands ("Bands", Float) = 4
        _DotSpacing ("Dot spacing", Float) = 7
        _DotDark ("Dot threshold", Float) = 0.42
        _Width ("Line width", Float) = 1.6
        _DepthEdge ("Depth edge", Float) = 0.06
        _NormalEdge ("Normal edge", Float) = 0.5
        _EdgeFade ("Edge fade distance", Float) = 160
        _Amount ("Amount", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "Comic"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float4 _Ink;
            float _Bands, _DotSpacing, _DotDark, _Width, _DepthEdge, _NormalEdge, _EdgeFade, _Amount;

            float Depth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            bool IsSky(float raw)
            {
            #if UNITY_REVERSED_Z
                return raw < 0.00001;
            #else
                return raw > 0.99999;
            #endif
            }

            float Edge(float2 uv, float depth, float3 normal)
            {
                float2 t = _ScreenSize.zw * _Width;
                float l = Depth(uv - float2(t.x, 0)), r = Depth(uv + float2(t.x, 0));
                float d = Depth(uv - float2(0, t.y)), u = Depth(uv + float2(0, t.y));
                float de = (abs(l + r - 2.0 * depth) + abs(u + d - 2.0 * depth)) / max(depth, 0.01);
                float3 nl = SampleSceneNormals(uv - float2(t.x, 0)), nr = SampleSceneNormals(uv + float2(t.x, 0));
                float3 nd = SampleSceneNormals(uv - float2(0, t.y)), nu = SampleSceneNormals(uv + float2(0, t.y));
                float ne = (4.0 - dot(normal, nl) - dot(normal, nr) - dot(normal, nd) - dot(normal, nu)) * 0.5;
                float fade = saturate(1.0 - depth / _EdgeFade);
                return saturate(step(_DepthEdge, de) + step(_NormalEdge, ne) * fade) * lerp(0.35, 1.0, fade);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 px = input.positionCS.xy;
                float3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;

                float lum = max(dot(color, float3(0.2126, 0.7152, 0.0722)), 1e-4);
                float scaled = lum * _Bands;
                float band = (floor(scaled) + smoothstep(0.42, 0.58, frac(scaled))) / _Bands;
                float3 cel = color * saturate(max(band, 0.06) / lum * 1.08);

                float2 g = float2(px.x + px.y, px.x - px.y) * 0.70710678 / _DotSpacing;
                float2 cell = frac(g) - 0.5;
                float radius = saturate((_DotDark - lum) / _DotDark) * 0.62;
                float dots = 1.0 - smoothstep(radius - 0.06, radius + 0.06, length(cell));
                cel = lerp(cel, cel * 0.35 + _Ink.rgb * 0.4, dots * step(0.001, radius));

                float raw = SampleSceneDepth(uv);
                if (!IsSky(raw))
                {
                    float depth = Depth(uv);
                    float e = Edge(uv, depth, SampleSceneNormals(uv));
                    cel = lerp(cel, _Ink.rgb, e);
                }
                return float4(lerp(color, cel, _Amount), 1.0);
            }
            ENDHLSL
        }
    }
}
