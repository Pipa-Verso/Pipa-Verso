// i09 (29/11/2026) — HORIZONTE DE SILHUETAS. Eduardo: "ali do gramado sem nada, andei um pouco aí apareceram os prédios ali, acho que
// deveria mostrar um pouco mesmo longe, tipo bem de leve, só pra não parecer que não tem nada".
// CORREÇÃO 06/12/2026 (itens 7 e 8 do Eduardo: "paredões azuis no céu" e "uma face gigante passa colada na câmera, o cenário some na bike"):
// o shader era OPACO (alfa 1, ZWrite On) e só sumia a menos de _HzPerto (80 m) pelo CENTRO do prisma; prismas gigantes (estátua 43x37x43 m,
// caixas 90x142 m das arquibancadas) viravam parede sólida e as faces planas passavam coladas na câmera. Agora:
//   1. TRANSPARENTE leve: Blend SrcAlpha OneMinusSrcAlpha, ZWrite Off, fila Transparent-50 (depois do céu, antes das transparentes
//      comuns); alfa = força (bem de leve). Um prisma por pixel (stencil bit 6) para prismas sobrepostos não somarem até virar parede.
//   2. Some inteiro (alfa 0, fora do recorte) quando a BORDA mais próxima do prisma (centro - raio) está dentro de _HzCheio (o fim do
//      anel médio carregado), com rampa suave de _Rampa metros depois (nada "pula").
//   3. Nunca cobre a tela: prisma cuja diagonal x _FatorTam passa da distância do centro some; e qualquer fragmento a menos de _FragMin
//      metros da câmera é descartado (clip).
// Uma malha só (Resources/Horizonte/HorizonteSilhuetas, gerada por tools/ue/rs/hz_regerar.cs): um prisma baixíssimo poly (8 vértices,
// 10 triângulos) por prédio/casa da ReeloCity, sempre carregado. Cada vértice é puxado pelo raio que sai da câmera até uma esfera logo
// antes do corte distante (_ProjectionParams.z × _HzRaio): na tela o prisma ocupa o mesmo lugar que o prédio de verdade ocuparia, mas
// fica atrás de todo o cenário carregado. Sem luz, sem textura, sem sombra: a cor é a da névoa (unity_FogColor) escurecida/azulada por
// _Tinta. UV0 do vértice = (centro x, centro y, centro z, RAIO da planta do prisma em m) — o raio é gravado pelo hz_regerar.cs.
// Globais postos pelo HorizonteSilhuetas.cs a cada 0,25 s: _HzPerto, _HzCheio, _HzLonge, _HzRaio.
// Ajustes (propriedades do material Resources/Horizonte/HorizonteSilhueta): _Tinta, _ForcaPerto, _ForcaLonge, _Rampa, _FragMin, _FatorTam.
Shader "PipaVerse/HorizonteSilhueta"
{
    Properties
    {
        _Tinta ("Tinta (multiplica a cor da névoa)", Color) = (0.62, 0.70, 0.84, 1)
        _ForcaPerto ("Alfa logo depois do anel carregado", Range(0, 1)) = 0.30
        _ForcaLonge ("Alfa no fundo (longe)", Range(0, 1)) = 0.14
        _Rampa ("Rampa de entrada depois de _HzCheio (m)", Range(1, 300)) = 60
        _FragMin ("Fragmento mais perto que isto (m) é descartado", Range(0, 200)) = 25
        _FatorTam ("Some se distância do centro < diagonal x isto", Range(0, 4)) = 1.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tinta; half _ForcaPerto; half _ForcaLonge; half _Rampa; half _FragMin; half _FatorTam;
        CBUFFER_END
        float _HzPerto, _HzCheio, _HzLonge, _HzRaio;

        struct Entrada { float4 posicao : POSITION; float4 centro : TEXCOORD0; };   // centro.xyz = centro do prisma, centro.w = raio da planta (m)
        struct Saida { float4 posicaoCS : SV_POSITION; half forca : TEXCOORD0; float3 posMundo : TEXCOORD1; };

        Saida VertSilhueta(Entrada e)
        {
            Saida s;
            float3 cam = GetCameraPositionWS();
            float3 w = TransformObjectToWorld(e.posicao.xyz);
            float3 c = TransformObjectToWorld(e.centro.xyz);          // centro do prédio (o mesmo nos 8 vértices: o prisma inteiro decide junto)
            float raioPrisma = max(e.centro.w, 0.0);                  // raio da planta do prisma (0 em malha antiga: cai no comportamento do centro)
            float dc = distance(c.xz, cam.xz);
            float dBorda = max(dc - raioPrisma, 0.0);                 // distância da câmera até a borda mais próxima da planta
            float fracao = _HzRaio > 0.0 ? _HzRaio : 0.98;            // sem o global posto: logo antes do corte
            float raio = _ProjectionParams.z * fracao;                // _ProjectionParams.z = corte distante da câmera
            float3 v = w - cam;
            float d = max(length(v), 0.001);
            float3 p = cam + v * (raio / d);                          // mesmo raio de visão, na esfera de raio "raio"
            float perto = _HzPerto, cheio = max(_HzCheio, _HzPerto + 1.0), longe = max(_HzLonge, cheio + 1.0);
            // entra: 0 enquanto a borda do prisma está dentro de _HzCheio (modelo de verdade carregado); sobe suave em _Rampa metros
            float entra = smoothstep(0.0, 1.0, saturate((dBorda - cheio) / max(_Rampa, 1.0)));
            float fundo = saturate((dc - cheio) / (longe - cheio));
            s.forca = (half)(entra * lerp(_ForcaPerto, _ForcaLonge, fundo));
            s.posMundo = w;
            s.posicaoCS = TransformWorldToHClip(p);
            // colado: a distância do centro é menor que a diagonal (2 x raio) x _FatorTam — o prisma nunca pode cobrir a tela
            bool colado = dc < raioPrisma * 2.0 * _FatorTam;
            // perto, colado ou câmera ortográfica (mapa): o prisma vai inteiro para fora do recorte
            if (entra <= 0.0 || colado || unity_OrthoParams.w > 0.5) s.posicaoCS = float4(0.0, 0.0, -2.0, 1.0);
            return s;
        }
        ENDHLSL

        Pass
        {
            Name "Silhueta"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            // um prisma por pixel: o bit 6 (64) do stencil marca o pixel já pintado, assim prismas sobrepostos na tela não somam alfa até virar parede
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertSilhueta
            #pragma fragment Frag

            half4 Frag(Saida s) : SV_Target
            {
                // rede de segurança: nenhum fragmento a menos de _FragMin m da câmera (a face colada nunca cobre a tela)
                clip(distance(s.posMundo, GetCameraPositionWS()) - _FragMin);
                half3 nevoa = unity_FogColor.rgb;
                return half4(nevoa * _Tinta.rgb, s.forca);
            }
            ENDHLSL
        }
        // sem pass DepthOnly: transparente não escreve profundidade (não vira parede para SSAO/profundidade)
    }
    FallBack Off
}
