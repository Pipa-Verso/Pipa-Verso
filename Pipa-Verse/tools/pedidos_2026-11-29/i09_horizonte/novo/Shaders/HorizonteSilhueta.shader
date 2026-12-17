// i09 (29/11/2026) — HORIZONTE DE SILHUETAS. Eduardo: "ali do gramado sem nada, andei um pouco aí apareceram os prédios ali, acho que
// deveria mostrar um pouco mesmo longe, tipo bem de leve, só pra não parecer que não tem nada".
// Uma malha só (Resources/Horizonte/HorizonteSilhuetas, gerada por tools/pedidos_2026-11-29/i09_horizonte/i09_gerar.cs): um prisma
// baixíssimo poly (8 vértices, 10 triângulos) por prédio/casa da ReeloCity, sempre carregado. Cada vértice é puxado pelo raio que sai
// da câmera até uma esfera logo antes do corte distante (_ProjectionParams.z × _HzRaio): na tela o prisma ocupa EXATAMENTE o mesmo
// lugar que o prédio de verdade ocuparia (mesma direção, mesmo tamanho angular), mas fica atrás de todo o cenário carregado — o
// corte da câmera (115/420/550 m) e o streaming por anéis não o apagam. Sem luz, sem textura, sem sombra: a cor é a da névoa
// (unity_FogColor, a mesma do horizonte do céu) um pouco escurecida/azulada por _Tinta, com força pequena (bem de leve).
// Prédio perto (centro a menos de _HzPerto, onde o streaming garante o modelo de verdade) some (prisma encolhido para fora do
// recorte); de _HzPerto a _HzCheio a força sobe de 0 até _ForcaPerto (nada "pula"); até _HzLonge cai para _ForcaLonge.
// Globais postos pelo HorizonteSilhuetas.cs a cada 0,25 s: _HzPerto, _HzCheio, _HzLonge, _HzRaio.
Shader "PipaVerse/HorizonteSilhueta"
{
    Properties
    {
        _Tinta ("Tinta (multiplica a cor da névoa)", Color) = (0.62, 0.70, 0.84, 1)
        _ForcaPerto ("Força logo depois do anel carregado", Range(0, 1)) = 0.35
        _ForcaLonge ("Força no fundo (longe)", Range(0, 1)) = 0.18
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tinta; half _ForcaPerto; half _ForcaLonge;
        CBUFFER_END
        float _HzPerto, _HzCheio, _HzLonge, _HzRaio;

        struct Entrada { float4 posicao : POSITION; float4 centro : TEXCOORD0; };
        struct Saida { float4 posicaoCS : SV_POSITION; half forca : TEXCOORD0; };

        Saida VertSilhueta(Entrada e)
        {
            Saida s;
            float3 cam = GetCameraPositionWS();
            float3 w = TransformObjectToWorld(e.posicao.xyz);
            float3 c = TransformObjectToWorld(e.centro.xyz);          // centro do prédio (o mesmo nos 8 vértices: o prisma inteiro decide junto)
            float dc = distance(c.xz, cam.xz);
            float fracao = _HzRaio > 0.0 ? _HzRaio : 0.98;            // sem o global posto: logo antes do corte
            float raio = _ProjectionParams.z * fracao;                // _ProjectionParams.z = corte distante da câmera
            float3 v = w - cam;
            float d = max(length(v), 0.001);
            float3 p = cam + v * (raio / d);                          // mesmo raio de visão, na esfera de raio "raio"
            float perto = _HzPerto, cheio = max(_HzCheio, _HzPerto + 1.0), longe = max(_HzLonge, cheio + 1.0);
            float entra = saturate((dc - perto) / (cheio - perto));
            float fundo = saturate((dc - cheio) / (longe - cheio));
            s.forca = (half)(entra * lerp(_ForcaPerto, _ForcaLonge, fundo));
            s.posicaoCS = TransformWorldToHClip(p);
            // perto (o modelo de verdade está carregado) ou câmera ortográfica (mapa): o prisma vai inteiro para fora do recorte
            if (entra <= 0.0 || unity_OrthoParams.w > 0.5) s.posicaoCS = float4(0.0, 0.0, -2.0, 1.0);
            return s;
        }
        ENDHLSL

        Pass
        {
            Name "Silhueta"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertSilhueta
            #pragma fragment Frag

            half4 Frag(Saida s) : SV_Target
            {
                half3 nevoa = unity_FogColor.rgb;
                return half4(nevoa * lerp(half3(1.0, 1.0, 1.0), _Tinta.rgb, s.forca), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertSilhueta
            #pragma fragment FragProfundidade

            half FragProfundidade(Saida s) : SV_Target { return s.posicaoCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
