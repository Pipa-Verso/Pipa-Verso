// Chuva etapa 3 (19/10/2026): poça d'água rasa (quad deitado no chão, posto pelo ChuvaPocas). Água escura e lisa que
// reflete o céu/sondas e as luzes (Forward+ do URP, UniversalFragmentPBR), com contorno irregular (ruído) que cresce com a
// umidade do chão (_ChuvaUmidade, global do ChuvaChao) e anéis de gota (procedurais, por célula) quando chove (_ChuvaAgora).
Shader "PipaVerse/PocaChuva"
{
    Properties
    {
        _CorAgua ("Cor da água", Color) = (0.045, 0.045, 0.04, 1)
        _Lisura ("Lisura", Range(0, 1)) = 0.93
        _Opacidade ("Opacidade no meio", Range(0, 1)) = 0.88
        _Aneis ("Força dos anéis", Range(0, 2)) = 1
        _Densidade ("Anéis por metro", Float) = 3.2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardPoca"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -2, -2
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CorAgua; half _Lisura; half _Opacidade; half _Aneis; float _Densidade;
            CBUFFER_END
            float _ChuvaUmidade;   // ChuvaChao (0–1)
            float _ChuvaAgora;     // ChuvaChao (= ClimaHorario.Chuva)
            float4 _ChuvaCeuCor;   // ChuvaPocas: cor do céu/horizonte deste quadro (névoa), já com dia/noite e clima
            #define MAX_LUZES 16
            float4 _ChuvaLuzPos[MAX_LUZES];   // ChuvaGotas: posição, w = 1/alcance²
            float4 _ChuvaLuzCor[MAX_LUZES];   // ChuvaGotas: cor × força × 0,35
            float _ChuvaLuzN;

            struct Entrada { float4 posicao : POSITION; float2 uv : TEXCOORD0; };
            struct Saida
            {
                float4 posicaoCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posicaoWS : TEXCOORD1;
                float semente : TEXCOORD2; float nevoa : TEXCOORD3;
            };

            float hash21(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float2 hash22(float2 p) { float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.xx + p3.yz) * p3.zy); }
            float ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), u.x), u.y);
            }

            Saida vert(Entrada e)
            {
                Saida s;
                float3 w = TransformObjectToWorld(e.posicao.xyz);
                s.posicaoWS = w; s.posicaoCS = TransformWorldToHClip(w); s.uv = e.uv;
                float3 origem = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                s.semente = hash21(origem.xz * 0.37);
                s.nevoa = ComputeFogFactor(s.posicaoCS.z);
                return s;
            }

            // anéis de gota: em cada célula cai uma gota de tempos em tempos; o anel abre e some
            float2 Aneis(float2 xz, float chuva)
            {
                float2 g = xz * _Densidade; float2 c0 = floor(g); float2 d = 0;
                [unroll] for (int j = -1; j <= 1; j++)
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float2 c = c0 + float2(i, j);
                    float h = hash21(c);
                    if (h > 0.25 + 0.7 * chuva) continue;                     // menos gotas na garoa
                    float fase = frac(_Time.y * (0.7 + h * 0.8) + h * 7.0);
                    float2 centro = c + hash22(c);
                    float2 v = g - centro; float r = length(v);
                    float raio = fase * 0.8;
                    float x = r - raio;
                    // onda que abre: derivada de um anel gaussiano (só entorta a normal, não desenha nada)
                    float inclinacao = -x * 18.0 * exp(-x * x * 55.0);
                    d += (r > 1e-4 ? v / r : 0) * inclinacao * (1.0 - fase) * (1.0 - fase) * saturate(r * 12.0);
                }
                return d;
            }

            half4 frag(Saida s) : SV_Target
            {
                // contorno irregular que cresce com a umidade (poça só aparece com chão bem molhado)
                float2 p = s.uv * 2.0 - 1.0;
                float n = ruido(p * 2.2 + s.semente * 31.0) * 0.55 + ruido(p * 5.1 + s.semente * 17.0) * 0.3 + ruido(p * 11.0 + s.semente * 5.0) * 0.15;
                float r = length(p) + (n - 0.5) * 0.75;
                float cresce = saturate((_ChuvaUmidade - 0.35) / 0.55);
                float borda = lerp(0.05, 0.92, cresce);
                float mascara = smoothstep(borda, borda - 0.3, r);
                // dentro da poça, partes mais rasas (o asfalto aparece): quebra a mancha lisa
                float raso = ruido(s.posicaoWS.xz * 1.7 + 3.1) * 0.6 + ruido(s.posicaoWS.xz * 4.3) * 0.4;
                mascara *= lerp(0.55, 1.0, smoothstep(0.3, 0.7, raso));
                if (mascara <= 0.002) discard;

                float chuva = saturate(_ChuvaAgora);
                float2 dn = chuva > 0.01 ? Aneis(s.posicaoWS.xz, chuva) * _Aneis * 0.22 : 0;
                float3 normalWS = normalize(float3(-dn.x, 1.0, -dn.y));

                InputData id = (InputData)0;
                id.positionWS = s.posicaoWS;
                id.positionCS = s.posicaoCS;
                id.normalWS = normalWS;
                id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(s.posicaoWS);
                id.shadowCoord = TransformWorldToShadowCoord(s.posicaoWS);
                id.fogCoord = s.nevoa;
                id.vertexLighting = 0;
                id.bakedGI = SampleSH(normalWS);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(s.posicaoCS);
                id.shadowMask = half4(1, 1, 1, 1);

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = _CorAgua.rgb; sd.metallic = 0; sd.specular = 0; sd.smoothness = _Lisura;
                sd.normalTS = float3(0, 0, 1); sd.occlusion = 1; sd.alpha = 1; sd.emission = 0;
                half4 c = UniversalFragmentPBR(id, sd);
                // espelho d'água: o céu refletido pela lei de Fresnel (água F0 = 0,02) — de cima a poça é escura e deixa ver o
                // fundo; olhando de longe/rasante ela vira o céu cinza. Os anéis entortam esse reflexo (por isso aparecem).
                float3 V = id.viewDirectionWS;
                float ndv = saturate(dot(normalWS, V));
                float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                float3 R = reflect(-V, normalWS);
                // céu refletido: claro perto do horizonte, mais escuro para cima, com variação (nuvem) — nada de cor chapada
                float alto = saturate(R.y);
                float nuvem = ruido(R.xz / max(R.y + 0.15, 0.1) * 0.8 + _Time.y * 0.01) ;
                float3 ceu = _ChuvaCeuCor.rgb * lerp(1.15, 0.55, alto) * lerp(0.75, 1.15, nuvem);
                float3 refl = ceu * fres * 0.9;
                // luzes refletidas (poste, farol, vitrine): reflexo nítido + halo, entortado pelos anéis
                int nl = (int)_ChuvaLuzN;
                [loop] for (int k = 0; k < MAX_LUZES; k++)
                {
                    if (k >= nl) break;
                    float3 dl = _ChuvaLuzPos[k].xyz - s.posicaoWS; float dist2 = dot(dl, dl);
                    float alcance2 = 1.0 / max(_ChuvaLuzPos[k].w, 1e-4);
                    float3 l = dl * rsqrt(max(dist2, 1e-4));
                    // reflexo ESTICADO no sentido da câmera (como luz em asfalto molhado): o erro entre o raio refletido e a
                    // luz é medido em dois eixos do chão — ao longo da linha câmera→luz (largo) e de lado (estreito)
                    float3 e = l - R;
                    float3 frente = V - normalWS * dot(V, normalWS); frente *= rsqrt(max(dot(frente, frente), 1e-5));
                    float3 lado = cross(normalWS, frente);
                    float ef = dot(e, frente), el = dot(e, lado);
                    float nitido = exp(-(el * el) / 0.00025 - (ef * ef) / 0.008);   // 3ª rodada: mais fino (perto virava mancha)
                    float halo = exp(-(el * el) / 0.002 - (ef * ef) / 0.04);
                    float lobo = nitido * 3.0 + halo * 0.175 * saturate(dot(R, l));   // halo pela metade (0,35 → 0,175)
                    float queda = saturate(1.0 - dist2 / (alcance2 * 9.0));          // reflexo vê a luz de bem mais longe que ela ilumina
                    refl += _ChuvaLuzCor[k].rgb * lobo * queda * (0.3 + fres);
                }
                c.rgb += refl;
                c.rgb = MixFog(c.rgb, s.nevoa);
                c.a = mascara * _Opacidade * lerp(0.6, 1.0, saturate(fres * 3.0));
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
