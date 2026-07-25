// Water.shader — URP animated water with normal scrolling, foam, and depth fade.
Shader "Aetherion/Water"
{
    Properties
    {
        _ShallowColor   ("Shallow Color",   Color)      = (0.2, 0.6, 0.8, 0.7)
        _DeepColor      ("Deep Color",      Color)      = (0.05, 0.2, 0.5, 0.9)
        _NormalMap      ("Normal Map",      2D)         = "bump" {}
        _NormalMap2     ("Normal Map 2",    2D)         = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,2)) = 0.5
        _Speed          ("Wave Speed",      Float)      = 0.3
        _Speed2         ("Wave Speed 2",    Float)      = 0.2
        _FoamTex        ("Foam Texture",    2D)         = "white" {}
        _FoamDepth      ("Foam Depth",      Float)      = 0.5
        _DepthFade      ("Depth Fade",      Float)      = 5.0
        _Smoothness     ("Smoothness",      Range(0,1)) = 0.95
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NormalMap);  SAMPLER(sampler_NormalMap);
            TEXTURE2D(_NormalMap2); SAMPLER(sampler_NormalMap2);
            TEXTURE2D(_FoamTex);    SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor, _DeepColor;
                float4 _NormalMap_ST, _NormalMap2_ST, _FoamTex_ST;
                float  _NormalStrength, _Speed, _Speed2, _FoamDepth, _DepthFade, _Smoothness;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 posHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posWS : TEXCOORD1; float4 screenPos : TEXCOORD2; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posHCS    = TransformObjectToHClip(IN.pos.xyz);
                OUT.posWS     = TransformObjectToWorld(IN.pos.xyz);
                OUT.uv        = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.posHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv1 = IN.uv + _Time.y * _Speed  * float2(1, 0.5);
                float2 uv2 = IN.uv + _Time.y * _Speed2 * float2(-0.5, 1);

                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap,  sampler_NormalMap,  uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap2, sampler_NormalMap2, uv2));
                half3 normal = normalize(half3((n1.xy + n2.xy) * _NormalStrength, 1));

                // Depth fade
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float surfDepth  = IN.screenPos.w;
                float depthDiff  = sceneDepth - surfDepth;
                float depthFade  = saturate(depthDiff / _DepthFade);

                // Color blend
                half4 waterColor = lerp(_ShallowColor, _DeepColor, depthFade);

                // Foam
                float foamMask = saturate(1 - depthDiff / _FoamDepth);
                half4 foam     = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, IN.uv * 3 + _Time.y * 0.1);
                waterColor.rgb = lerp(waterColor.rgb, half3(1,1,1), foam.r * foamMask);

                // Simple specular
                float3 viewDir = GetWorldSpaceNormalizeViewDir(IN.posWS);
                float3 lightDir = normalize(_MainLightPosition.xyz);
                float3 halfDir  = normalize(viewDir + lightDir);
                float  spec     = pow(saturate(dot(normal, halfDir)), 64) * _Smoothness;
                waterColor.rgb += spec * _MainLightColor.rgb;

                return waterColor;
            }
            ENDHLSL
        }
    }
}
