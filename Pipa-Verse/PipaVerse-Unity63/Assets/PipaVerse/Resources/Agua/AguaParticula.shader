// Partículas embaixo d'água (18/10/2026): bolha (anel claro com brilho) ou sujeira boiando (ponto suave).
// Forma desenhada no próprio shader pelo uv do quad (sem textura). Cor/alfa vêm da cor do vértice do ParticleSystem.
Shader "Hidden/PipaVerse/AguaParticula"
{
    Properties
    {
        _Modo ("Modo (0 bolha, 1 sujeira)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Modo;
            CBUFFER_END

            struct Atributos { float4 posicaoOS : POSITION; float4 cor : COLOR; float2 uv : TEXCOORD0; };
            struct Variaveis { float4 posicaoCS : SV_POSITION; float4 cor : COLOR; float2 uv : TEXCOORD0; };

            Variaveis vert(Atributos e)
            {
                Variaveis s;
                s.posicaoCS = TransformObjectToHClip(e.posicaoOS.xyz);
                s.cor = e.cor;
                s.uv = e.uv;
                return s;
            }

            half4 frag(Variaveis e) : SV_Target
            {
                float2 d = e.uv * 2.0 - 1.0;
                float r = length(d);
                if (r > 1.0) discard;
                float3 luz = SampleSH(float3(0, 1, 0)) + GetMainLight().color * 0.3;
                if (_Modo < 0.5)
                {
                    float anel = smoothstep(0.62, 0.9, r) * (1.0 - smoothstep(0.9, 1.0, r));
                    float brilho = 1.0 - smoothstep(0.0, 0.22, length(d - float2(-0.35, 0.38)));
                    float a = saturate(anel * 0.85 + brilho * 0.9 + 0.06);
                    return half4(saturate(e.cor.rgb * luz * 1.6 + brilho), a * e.cor.a);
                }
                float a = (1.0 - smoothstep(0.0, 1.0, r)) * e.cor.a;
                return half4(e.cor.rgb * luz, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
