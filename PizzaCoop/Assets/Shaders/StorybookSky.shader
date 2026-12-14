// Gradient sky for the Storybook look: peach horizon to pale blue, with a soft warm glow around the sun.
Shader "PizzaRush/StorybookSky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.98, 0.80, 0.66, 1)
        _Mid ("Mid", Color) = (0.80, 0.86, 0.95, 1)
        _Zenith ("Zenith", Color) = (0.55, 0.72, 0.92, 1)
        _Ground ("Below horizon", Color) = (0.96, 0.78, 0.66, 1)
        _SunGlow ("Sun glow colour", Color) = (1.0, 0.85, 0.55, 1)
        _SunSize ("Sun glow size", Range(0.5, 0.999)) = 0.93
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Horizon, _Mid, _Zenith, _Ground, _SunGlow; float _SunSize;
            CBUFFER_END
            struct A { float4 posOS:POSITION; };
            struct V { float4 posCS:SV_POSITION; float3 dir:TEXCOORD0; };
            V vert(A i) { V o; o.posCS = TransformObjectToHClip(i.posOS.xyz); o.dir = i.posOS.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 up = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0.0, 0.25, h));
                up = lerp(up, _Zenith.rgb, smoothstep(0.2, 0.9, h));
                float3 col = lerp(_Ground.rgb, up, smoothstep(-0.06, 0.02, h));
                float3 sunDir = _MainLightPosition.xyz; // direction toward the light
                float s = saturate(dot(d, sunDir));
                float glow = smoothstep(_SunSize - 0.12, 1.0, s);
                col = lerp(col, _SunGlow.rgb, glow * 0.55);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
