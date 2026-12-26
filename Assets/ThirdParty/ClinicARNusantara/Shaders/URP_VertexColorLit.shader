Shader "KlinikNusantara/URP VertexColor Lit"
{
    Properties
    {
        _BaseColor ("Base Color Tint", Color) = (1, 1, 1, 1)
        _WhiteBlend ("White Blend (Gauze)", Range(0, 1)) = 0.0
        _UseVertexAlpha ("Use Vertex Alpha", Range(0, 1)) = 0.0
        _AlphaScale ("Alpha Scale", Range(0, 1)) = 1.0
        _AmbientBoost ("Ambient Boost", Range(0, 1)) = 0.35
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Blend [_SrcBlend] [_DstBlend]
            Cull Back
            ZTest LEqual
            ZWrite [_ZWrite]

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma prefer_hlslcc gles
            #pragma exclude_renderers d3d11_9x
            #pragma target 2.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _WhiteBlend;
                half _UseVertexAlpha;
                half _AlphaScale;
                half _AmbientBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 vcol = input.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    vcol.rgb = SRGBToLinear(vcol.rgb);
                #endif

                half3 albedo = lerp(vcol.rgb, half3(0.95h, 0.96h, 0.98h), _WhiteBlend) * _BaseColor.rgb;
                half alpha = lerp(1.0h, vcol.a, _UseVertexAlpha) * _BaseColor.a * _AlphaScale;

                half3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 ambient = SampleSH(normalWS);
                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half3 lit = albedo * (ambient + mainLight.color * (ndotl * mainLight.shadowAttenuation + _AmbientBoost * 0.25h));

                return half4(lit, alpha);
            }

            ENDHLSL
        }
    }
}
