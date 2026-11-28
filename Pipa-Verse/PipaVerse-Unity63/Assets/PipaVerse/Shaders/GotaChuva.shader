// Chuva 2c (19/10/2026): gota/respingo de chuva (partícula, alfa) que ACENDE perto das luzes. De noite a chuva some no escuro;
// na vida real a gente só vê a gota onde tem luz batendo nela (poste, farol, vitrine). Por vértice (barato): soma as até 16
// luzes pontuais mais perto da câmera (postes do CicloDiaNoite, luzes das lojas) com queda suave até o alcance de cada uma,
// mais um pouco de luz perto do jogador à noite. A gota acesa fica mais clara e um pouco mais opaca (espalha a luz), na cor
// da luz — sem virar "neve": o risco continua fino e transparente. Globais postos pelo ChuvaGotas: _ChuvaLuzPos/_ChuvaLuzCor/
// _ChuvaLuzN/_ChuvaPerto.
Shader "PipaVerse/GotaChuva"
{
    Properties
    {
        _BaseMap ("Textura", 2D) = "white" {}
        _BaseColor ("Cor", Color) = (1, 1, 1, 1)
        _Brilho ("Força das luzes na gota", Float) = 0.55
        _Espalha ("Opacidade extra na luz", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "ForwardChuva"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_LUZES 16
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Brilho; half _Espalha;
            CBUFFER_END
            float4 _ChuvaLuzPos[MAX_LUZES];   // xyz posição, w = 1 / alcance²
            float4 _ChuvaLuzCor[MAX_LUZES];   // rgb = cor × força
            float _ChuvaLuzN;
            float4 _ChuvaPerto;               // xyz câmera, w = luz perto do jogador (noite)

            struct Entrada { float4 posicao : POSITION; half4 cor : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Saida { float4 posicao : SV_POSITION; half4 cor : COLOR; float2 uv : TEXCOORD0; float nevoa : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Saida vert(Entrada e)
            {
                Saida s;
                UNITY_SETUP_INSTANCE_ID(e);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(s);
                float3 w = TransformObjectToWorld(e.posicao.xyz);
                s.posicao = TransformWorldToHClip(w);
                s.uv = TRANSFORM_TEX(e.uv, _BaseMap);
                float3 luz = 0;
                int n = (int)_ChuvaLuzN;
                [loop] for (int k = 0; k < MAX_LUZES; k++)
                {
                    if (k >= n) break;
                    float3 d = _ChuvaLuzPos[k].xyz - w;
                    float a = saturate(1.0 - dot(d, d) * _ChuvaLuzPos[k].w);
                    luz += _ChuvaLuzCor[k].rgb * (a * a);
                }
                float dc = distance(w, _ChuvaPerto.xyz);
                luz += _ChuvaPerto.w * saturate(1.0 - dc / 7.0);
                half4 c = e.cor * _BaseColor;
                float l = dot(luz, float3(0.3333, 0.3333, 0.3333));
                c.rgb += luz * _Brilho;
                c.a = saturate(c.a * (1.0 + l * _Espalha));
                s.cor = c;
                s.nevoa = ComputeFogFactor(s.posicao.z);
                return s;
            }

            half4 frag(Saida s) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv);
                half4 c = t * s.cor;
                c.rgb = MixFog(c.rgb, s.nevoa);
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
