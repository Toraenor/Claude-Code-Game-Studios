// Storybook Cel (art bible section 1): one flat shape, one soft shadow step with a blue-violet tint,
// warm rim, painted-paper grain, and a constant-pixel ink outline drawn by an inverted hull in a second pass.
Shader "PizzaRush/StorybookToon"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Painted albedo (optional)", 2D) = "white" {}
        [Header(Shadow step)]
        _ShadowTint ("Shadow tint", Color) = (0.357, 0.290, 0.541, 1)
        _ShadowStrength ("Shadow tint strength", Range(0,1)) = 0.6
        _StepThreshold ("Step position", Range(-0.5,0.8)) = 0.12
        _StepSoftness ("Step softness", Range(0.001,0.5)) = 0.06
        [Header(Rim and ambient)]
        _RimColor ("Rim colour", Color) = (1.0, 0.82, 0.55, 1)
        _RimPower ("Rim power", Range(0.5,8)) = 3.0
        _RimStrength ("Rim strength", Range(0,1)) = 0.35
        _AmbientStrength ("Ambient strength", Range(0,1)) = 0.35
        [Header(Painted paper)]
        _GrainScale ("Brush scale", Float) = 3.0
        _GrainStrength ("Brush strength", Range(0,0.5)) = 0.12
        _PaperStrength ("Paper grain strength", Range(0,0.2)) = 0.05
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        [Header(Outline)]
        _OutlineColor ("Outline colour", Color) = (0.118, 0.102, 0.169, 1)
        _OutlineWidth ("Outline width (pixels at 1080p)", Range(0,8)) = 3
        _OutlineFogFade ("Outline tints toward fog", Range(0,1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float4 _BaseMap_ST;
            float4 _ShadowTint; float _ShadowStrength, _StepThreshold, _StepSoftness;
            float4 _RimColor; float _RimPower, _RimStrength, _AmbientStrength;
            float _GrainScale, _GrainStrength, _PaperStrength;
            float4 _OutlineColor; float _OutlineWidth, _OutlineFogFade; float4 _EmissionColor;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 posOS:POSITION; float3 nOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 posCS:SV_POSITION; float2 uv:TEXCOORD0; float3 nWS:TEXCOORD1; float3 posWS:TEXCOORD2; float fog:TEXCOORD3; };

            V vert(A i)
            {
                V o;
                VertexPositionInputs p = GetVertexPositionInputs(i.posOS.xyz);
                o.posCS = p.positionCS; o.posWS = p.positionWS;
                o.nWS = TransformObjectToWorldNormal(i.nOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float VNoise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f*f*(3.0-2.0*f);
                return lerp(lerp(lerp(Hash(i+float3(0,0,0)),Hash(i+float3(1,0,0)),f.x), lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x), f.y),
                            lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x), lerp(Hash(i+float3(0,1,1)),Hash(i+float3(1,1,1)),f.x), f.y), f.z);
            }

            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.nWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.posWS));
                float4 shadowCoord = TransformWorldToShadowCoord(i.posWS);
                Light l = GetMainLight(shadowCoord);

                // painted albedo: optional map, plus brush-stroke value variation in world space
                float3 albedo = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float brush = VNoise(i.posWS * _GrainScale) * 0.65 + VNoise(i.posWS * _GrainScale * 3.1) * 0.35;
                albedo *= 1.0 + (brush - 0.5) * 2.0 * _GrainStrength;
                float paper = VNoise(float3(i.posCS.xy * 0.5, 0.0)); // screen-space paper tooth
                albedo *= 1.0 + (paper - 0.5) * 2.0 * _PaperStrength;

                // one soft shadow step; cast shadows push the same step
                float ndl = dot(n, l.direction);
                float lit = smoothstep(_StepThreshold - _StepSoftness, _StepThreshold + _StepSoftness, ndl);
                lit *= smoothstep(0.15, 0.55, l.shadowAttenuation) ;
                float3 shadowMul = lerp(float3(1,1,1), _ShadowTint.rgb * 1.7, _ShadowStrength);
                float3 litCol = albedo * l.color;
                float3 shadCol = albedo * shadowMul * lerp(float3(1,1,1), l.color, 0.5);
                float3 col = lerp(shadCol, litCol, lit);

                // gradient ambient so the shadow side stays cool and never grey
                col += albedo * SampleSH(n) * _AmbientStrength;

                // warm rim on the lit side
                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower) * saturate(ndl + 0.35);
                col += _RimColor.rgb * rim * _RimStrength * l.color;

                col += _EmissionColor.rgb;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            Offset 2, 4   // the hull sits behind the surfaces it touches: no ink flicker where parts meet
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct A { float4 posOS:POSITION; float3 nOS:NORMAL; float3 smooth:TEXCOORD3; };
            struct V { float4 posCS:SV_POSITION; float fog:TEXCOORD0; };

            V vert(A i)
            {
                V o;
                // averaged normal baked into uv4 on import (closes hard-edge gaps); falls back to the normal
                float3 nOS = dot(i.smooth, i.smooth) > 0.001 ? i.smooth : i.nOS;
                float3 posWS = TransformObjectToWorld(i.posOS.xyz);
                float3 nWS = normalize(TransformObjectToWorldNormal(nOS));
                float4 posCS = TransformWorldToHClip(posWS);
                float2 dirCS = normalize(TransformWorldToHClipDir(nWS).xy);
                float2 px = (_OutlineWidth * (_ScreenParams.y / 1080.0)) * 2.0 / _ScreenParams.xy;
                posCS.xy += dirCS * px * posCS.w;
                o.posCS = posCS;
                o.fog = ComputeFogFactor(posCS.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 c = _OutlineColor.rgb;
                float3 fogged = MixFog(c, i.fog);
                return half4(lerp(c, fogged, _OutlineFogFade), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 posOS:POSITION; float3 nOS:NORMAL; };
            struct V { float4 posCS:SV_POSITION; };
            V vert(A i)
            {
                V o;
                float3 posWS = TransformObjectToWorld(i.posOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(i.nOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE * posCS.w);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE * posCS.w);
                #endif
                o.posCS = posCS; return o;
            }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 posOS:POSITION; };
            struct V { float4 posCS:SV_POSITION; };
            V vert(A i) { V o; o.posCS = TransformObjectToHClip(i.posOS.xyz); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
