// Embaixo d'água (18/10/2026): triângulo que cobre a tela inteira, desenhado depois da água e dos transparentes.
// Nada de câmera extra nem RenderTexture: usa só a profundidade da cena (já ligada no URP para a água).
// _Modo 0 = reflexos de luz no fundo (soma), 1 = absorção da cor (multiplica: o vermelho some primeiro),
//       2 = neblina da água + linha d'água + gotas na lente (mistura).
// Cada modo vai num material próprio com fila crescente (EmbaixoDagua.cs), então a ordem é garantida.
Shader "Hidden/PipaVerse/AguaTela"
{
    Properties
    {
        _Modo ("Modo", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Origem ("Blend origem", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Destino ("Blend destino", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "AguaTela"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend [_Origem] [_Destino]
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _Modo;
            // globais postos pelo EmbaixoDagua.cs
            float _AguaNivel;        // altura da superfície perto da câmera (m)
            float _AguaDensidade;    // neblina por metro
            float4 _AguaCor;         // cor da água iluminada (antes da luz do céu/sol)
            float4 _AguaAbsorcao;    // absorção por metro (r, g, b)
            float _AguaMolhado;      // 1 logo que sai da água, vai a 0 (gotas na lente)
            float _AguaCausticas;    // força dos reflexos de luz no fundo
            float4 _AguaCamPos;      // posição da câmera principal (outras câmeras, como a do minimapa, não desenham)

            struct Atributos { float4 posicaoOS : POSITION; };
            struct Variaveis { float4 posicaoCS : SV_POSITION; };

            Variaveis vert(Atributos e)
            {
                Variaveis s;
                // o triângulo vem com x,y em (-1,-1)(3,-1)(-1,3): cobre a tela sem depender da posição do objeto
                s.posicaoCS = float4(e.posicaoOS.xy, UNITY_NEAR_CLIP_VALUE, 1.0);
                return s;
            }

            // reflexos de luz (cáusticas) procedurais, repetem a cada 'periodo' metros
            float Causticas(float2 pm, float t)
            {
                float2 p = fmod(abs(pm) * (6.2831853 / 5.0), 6.2831853) - 250.0;
                float2 i = p;
                float c = 1.0;
                float inten = 0.005;
                [unroll] for (int n = 0; n < 4; n++)
                {
                    float tt = t * (1.0 - (3.5 / float(n + 1)));
                    i = p + float2(cos(tt - i.x) + sin(tt + i.y), sin(tt - i.y) + cos(tt + i.x));
                    c += 1.0 / length(float2(p.x / (sin(i.x + tt) / inten), p.y / (cos(i.y + tt) / inten)));
                }
                c /= 4.0;
                c = 1.17 - pow(abs(c), 1.4);
                return pow(abs(c), 8.0);
            }

            float NivelOndulado(float3 p, float t)
            {
                return _AguaNivel + 0.025 * sin(p.x * 3.1 + t * 2.3) + 0.018 * sin(p.z * 4.3 - t * 1.9) + 0.01 * sin((p.x + p.z) * 9.0 + t * 4.0);
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            // gotas escorrendo na lente (só a forma: anel claro + centro escuro, sem refração)
            float4 Gotas(float2 uv, float t)
            {
                float aspecto = _ScaledScreenParams.x / _ScaledScreenParams.y;
                float2 g = float2(uv.x * aspecto, uv.y) * float2(9.0, 6.0);
                float2 cel = floor(g);
                float r = Hash(cel);
                if (r < 0.45) return 0;
                float desce = frac(t * (0.08 + r * 0.2) + r * 7.0);
                float2 centro = cel + float2(0.2 + 0.6 * frac(r * 13.0), 1.0 - desce);
                float2 d = (g - centro) * float2(1.0, 0.75);
                float raio = 0.12 + 0.18 * frac(r * 31.0);
                float dist = length(d);
                float dentro = 1.0 - smoothstep(raio * 0.85, raio, dist);
                float anel = smoothstep(raio * 0.55, raio * 0.9, dist) * dentro;
                // rastro molhado acima da gota
                float rastro = (1.0 - smoothstep(0.0, raio * 0.35, abs(d.x))) * step(0.0, d.y) * (1.0 - smoothstep(0.0, 1.2, d.y)) * 0.35;
                float a = saturate(anel * 0.55 + dentro * 0.12 + rastro * 0.25);
                return float4(lerp(0.15, 1.0, anel).xxx, a);
            }

            half4 frag(Variaveis e) : SV_Target
            {
                float2 uv = e.posicaoCS.xy / _ScaledScreenParams.xy;
                float t = _Time.y;
                float3 cam = _WorldSpaceCameraPos;
                if (distance(cam, _AguaCamPos.xyz) > 1.0) discard;
                float3 pPerto = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                float nivel = NivelOndulado(pPerto, t);
                bool fora = pPerto.y > nivel;

                if (fora)
                {
                    // acima da linha d'água: só as gotas na lente, no modo de mistura
                    if (_Modo < 1.5 || _AguaMolhado <= 0.001) discard;
                    float4 gt = Gotas(uv, t);
                    float bordaLinha = 1.0 - smoothstep(0.0, 0.012, pPerto.y - nivel);    // menisco logo acima da linha
                    float4 cor = float4(gt.rgb, gt.a * _AguaMolhado);
                    cor = lerp(cor, float4(0.85, 0.92, 0.95, 0.5), bordaLinha * step(0.0, _AguaMolhado));
                    return half4(cor);
                }

                // ---- ponto da cena atrás deste pixel
                #if UNITY_REVERSED_Z
                    float bruto = SampleSceneDepth(uv);
                    bool ceu = bruto <= 0.000001;
                #else
                    float bruto = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(uv));
                    bool ceu = bruto >= 0.999999;
                #endif
                float3 pCena = ComputeWorldSpacePosition(uv, bruto, UNITY_MATRIX_I_VP);
                float3 raio = pCena - cam;
                float distCena = ceu ? 1000.0 : length(raio);
                float3 dir = normalize(pPerto - cam);
                // o olhar só atravessa água até a superfície (dali para cima é ar)
                float dist = distCena;
                float subir = _AguaNivel - cam.y;
                if (dir.y > 0.0001 && subir > 0.0) dist = min(dist, subir / dir.y);
                dist = max(dist, 0.0);

                // luz que chega embaixo d'água: céu + sol, apagando com a profundidade da câmera
                Light sol = GetMainLight();
                float profCam = max(0.0, _AguaNivel - cam.y);
                float altoSol = saturate(sol.direction.y * 1.4 + 0.1);
                float3 luzCeu = SampleSH(float3(0, 1, 0));
                float3 luz = (luzCeu * 0.9 + sol.color * altoSol * 0.45) * exp(-profCam * 0.18);

                if (_Modo < 0.5)
                {
                    // ---- cáusticas no que está embaixo d'água e virado para cima
                    if (ceu || pCena.y > _AguaNivel - 0.02) discard;
                    float3 nCena = normalize(cross(ddy(pCena), ddx(pCena)));
                    float cima = saturate(abs(nCena.y) * 1.3 - 0.2);
                    float prof = _AguaNivel - pCena.y;
                    float4 coord = TransformWorldToShadowCoord(pCena);
                    float sombra = MainLightRealtimeShadow(coord);
                    // a luz entra torta pela direção do sol: desloca o desenho com a profundidade
                    float2 desl = sol.direction.xz / max(sol.direction.y, 0.25) * prof;
                    float c = Causticas(pCena.xz + desl, t * 0.9) + Causticas(pCena.xz * 1.37 + desl + 3.1, t * 0.7) * 0.6;
                    float atenua = exp(-prof * 0.18) * exp(-dist * 0.08) * cima * sombra * altoSol;
                    return half4(sol.color * c * atenua * _AguaCausticas, 1.0);
                }
                if (_Modo < 1.5)
                {
                    // ---- absorção: a cor da cena perde o vermelho, depois o verde, com a distância
                    float3 trans = exp(-_AguaAbsorcao.rgb * dist);
                    return half4(trans, 1.0);
                }

                // ---- neblina da água
                float neb = 1.0 - exp(-dist * _AguaDensidade);
                float3 corNeb = _AguaCor.rgb * luz;
                // um pouco mais claro olhando para cima (luz entrando), mais escuro olhando para baixo
                corNeb *= lerp(0.55, 1.35, saturate(dir.y * 0.5 + 0.5));
                // feixes de luz vindo de cima (raios crepusculares) — leves, só olhando para cima
                float feixe = Causticas(pPerto.xz * 0.35 + dir.xz * 2.0, t * 0.3);
                corNeb += sol.color * altoSol * feixe * 0.04 * saturate(dir.y) * exp(-profCam * 0.3);
                float alfa = neb;
                // linha d'água: faixa escura e borrada logo abaixo da superfície, na própria lente
                float abaixo = nivel - pPerto.y;
                float linha = 1.0 - smoothstep(0.0, 0.015, abaixo);
                corNeb = lerp(corNeb, corNeb * 0.35, linha);
                alfa = max(alfa, linha * 0.85);
                return half4(corNeb, saturate(alfa));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
