// 16/10/2026 — espelho do Prólogo: mostra o reflexo (RenderTexture da câmera espelhada) pelas coordenadas de tela.
Shader "PipaVerse/EspelhoTela"
{
    Properties
    {
        _MainTex ("Reflexo", 2D) = "black" {}
        _Tom ("Tom do vidro", Color) = (0.93, 0.95, 0.97, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Espelho"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tom;
            CBUFFER_END

            struct Entrada { float4 posicao : POSITION; };
            struct Saida { float4 posicao : SV_POSITION; float4 tela : TEXCOORD0; };

            Saida Vert(Entrada e)
            {
                Saida s;
                s.posicao = TransformObjectToHClip(e.posicao.xyz);
                s.tela = ComputeScreenPos(s.posicao);
                return s;
            }

            half4 Frag(Saida s) : SV_Target
            {
                float2 uv = s.tela.xy / s.tela.w;
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Tom;
            }
            ENDHLSL
        }
    }
}
