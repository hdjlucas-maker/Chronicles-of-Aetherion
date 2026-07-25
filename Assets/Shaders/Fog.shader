// ============================================================
// Fog.shader — Volumetric Height Fog (URP Compatible)
// Chronicles of Aetherion | Lucas.dev
// ============================================================
// Features:
//   - Height-based fog (denser near ground)
//   - Distance-based fog
//   - Biome color tinting
//   - Variable density
//   - Day/night color blending
// ============================================================

Shader "Aetherion/Fog"
{
    Properties
    {
        _FogColor       ("Fog Color (Day)",   Color)  = (0.7, 0.8, 0.9, 1.0)
        _FogColorNight  ("Fog Color (Night)", Color)  = (0.05, 0.05, 0.15, 1.0)
        _FogColorBiome  ("Fog Color (Biome)", Color)  = (0.7, 0.8, 0.9, 1.0)
        _BiomeFogBlend  ("Biome Blend",       Range(0,1)) = 0.0

        _FogDensity     ("Fog Density",       Range(0, 0.1)) = 0.01
        _FogStart       ("Fog Start Distance",Float) = 20.0
        _FogEnd         ("Fog End Distance",  Float) = 200.0

        _HeightFogDensity ("Height Fog Density", Range(0, 1)) = 0.3
        _HeightFogBase    ("Height Fog Base Y",  Float) = 0.0
        _HeightFogRange   ("Height Fog Range",   Float) = 30.0

        _DayNightBlend  ("Day/Night Blend",   Range(0,1)) = 0.0
        _MainTex        ("Main Texture",      2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "FogPass"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 worldPos    : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _FogColor;
                float4 _FogColorNight;
                float4 _FogColorBiome;
                float  _BiomeFogBlend;
                float  _FogDensity;
                float  _FogStart;
                float  _FogEnd;
                float  _HeightFogDensity;
                float  _HeightFogBase;
                float  _HeightFogRange;
                float  _DayNightBlend;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.worldPos    = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);

                // Distance fog factor
                float3 camPos = _WorldSpaceCameraPos;
                float dist = distance(OUT.worldPos, camPos);
                OUT.fogFactor = saturate((dist - _FogStart) / (_FogEnd - _FogStart));

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                // Base fog color: blend day/night
                half4 baseFogColor = lerp(_FogColor, _FogColorNight, _DayNightBlend);

                // Biome tint
                baseFogColor = lerp(baseFogColor, _FogColorBiome, _BiomeFogBlend);

                // Height fog
                float heightAboveBase = IN.worldPos.y - _HeightFogBase;
                float heightFog = saturate(1.0 - (heightAboveBase / _HeightFogRange));
                heightFog *= _HeightFogDensity;

                // Combined fog alpha
                float fogAlpha = saturate(IN.fogFactor + heightFog);

                // Apply fog to texture
                half4 finalColor = lerp(texColor, baseFogColor, fogAlpha);
                finalColor.a = texColor.a * fogAlpha;

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
