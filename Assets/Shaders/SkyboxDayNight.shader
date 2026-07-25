// SkyboxDayNight.shader — Procedural skybox with day/night cycle.
// Driven by DayNightCycle.cs via shader properties.
Shader "Aetherion/SkyboxDayNight"
{
    Properties
    {
        _DayTopColor    ("Day Top",     Color) = (0.2, 0.5, 1.0, 1)
        _DayHorizon     ("Day Horizon", Color) = (0.7, 0.85, 1.0, 1)
        _SunsetColor    ("Sunset",      Color) = (1.0, 0.4, 0.1, 1)
        _NightTopColor  ("Night Top",   Color) = (0.02, 0.02, 0.08, 1)
        _NightHorizon   ("Night Horizon",Color)= (0.05, 0.05, 0.15, 1)
        _SunDir         ("Sun Direction",Vector)= (0,1,0,0)
        _SunColor       ("Sun Color",   Color) = (1.0, 0.95, 0.8, 1)
        _SunSize        ("Sun Size",    Float) = 0.02
        _MoonDir        ("Moon Direction",Vector)=(0,-1,0,0)
        _MoonColor      ("Moon Color",  Color) = (0.8, 0.85, 1.0, 1)
        _MoonSize       ("Moon Size",   Float) = 0.015
        _TimeOfDay      ("Time of Day", Range(0,1)) = 0.25
        _StarsTex       ("Stars",       2D)    = "black" {}
        _StarsIntensity ("Stars Intensity", Float) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_StarsTex); SAMPLER(sampler_StarsTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _DayTopColor, _DayHorizon, _SunsetColor;
                float4 _NightTopColor, _NightHorizon;
                float4 _SunDir, _SunColor;
                float  _SunSize;
                float4 _MoonDir, _MoonColor;
                float  _MoonSize;
                float  _TimeOfDay;
                float  _StarsIntensity;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; };
            struct Varyings   { float4 posHCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posHCS = TransformObjectToHClip(IN.pos.xyz);
                OUT.dir    = IN.pos.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dir);
                float  up  = saturate(dir.y);
                float  dn  = saturate(-dir.y);

                // Day/night blend based on sun elevation
                float sunElevation = dot(normalize(_SunDir.xyz), float3(0,1,0));
                float dayBlend     = saturate(sunElevation * 2 + 0.5);
                float sunsetBlend  = saturate(1 - abs(sunElevation) * 4);

                // Sky gradient
                float3 dayColor   = lerp(_DayHorizon.rgb,  _DayTopColor.rgb,  up);
                float3 nightColor = lerp(_NightHorizon.rgb, _NightTopColor.rgb, up);
                float3 skyColor   = lerp(nightColor, dayColor, dayBlend);
                skyColor          = lerp(skyColor, _SunsetColor.rgb, sunsetBlend * (1 - up));

                // Sun disc
                float sunDot  = dot(dir, normalize(_SunDir.xyz));
                float sunDisc = smoothstep(_SunSize, _SunSize * 0.5, acos(sunDot));
                skyColor     += _SunColor.rgb * sunDisc * dayBlend;

                // Moon disc
                float moonDot  = dot(dir, normalize(_MoonDir.xyz));
                float moonDisc = smoothstep(_MoonSize, _MoonSize * 0.5, acos(moonDot));
                skyColor      += _MoonColor.rgb * moonDisc * (1 - dayBlend);

                // Stars
                float2 starsUV = float2(atan2(dir.x, dir.z) / (2 * 3.14159) + 0.5, asin(dir.y) / 3.14159 + 0.5);
                float3 stars   = SAMPLE_TEXTURE2D(_StarsTex, sampler_StarsTex, starsUV).rgb;
                skyColor      += stars * _StarsIntensity * (1 - dayBlend) * up;

                return half4(skyColor, 1);
            }
            ENDHLSL
        }
    }
}
