// Profundidade do cabelo Genies (09/10/2026). O shader do cabelo do Genies (MegaHair_P) é TRANSPARENTE e não grava profundidade:
// com centenas de cartões de mecha, o Unity desenhava mechas de trás por cima das da frente conforme o ângulo da câmera (buracos,
// mechas cortadas, couro aparecendo — "quando mexe a câmera", em todas as animações). Este passe grava só a PROFUNDIDADE das partes
// sólidas das mechas (recorte pela transparência da própria textura do cabelo) logo antes do cabelo transparente (fila 2999 < 3000):
// o cabelo transparente depois só aparece onde está a mecha da frente. Não desenha cor.
Shader "PipaVerse/CabeloProfundidade"
{
    Properties
    {
        _AlbedoTransparency ("Cabelo (alfa)", 2D) = "white" {}
        _Corte ("Corte do alfa", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }
        Pass
        {
            Name "CabeloProfundidade"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_AlbedoTransparency); SAMPLER(sampler_AlbedoTransparency);
            CBUFFER_START(UnityPerMaterial)
                float4 _AlbedoTransparency_ST;
                float _Corte;
            CBUFFER_END

            struct Entrada { float4 posicao : POSITION; float2 uv : TEXCOORD0; };
            struct Saida { float4 posicao : SV_POSITION; float2 uv : TEXCOORD0; };

            Saida vert(Entrada e)
            {
                Saida s;
                s.posicao = TransformObjectToHClip(e.posicao.xyz);
                s.uv = e.uv;
                return s;
            }

            half4 frag(Saida s) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_AlbedoTransparency, sampler_AlbedoTransparency, s.uv).a;
                clip(a - _Corte);
                return 0;
            }
            ENDHLSL
        }
    }
}
