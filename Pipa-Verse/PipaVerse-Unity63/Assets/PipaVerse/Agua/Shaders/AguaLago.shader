// Água de lago raso (Parque Solto, 05/10/2026).
// - Ondas de Gerstner pequenas no vértice (mesmas fórmulas de AguaLago.cs, que usa a altura para a física)
// - Ondulação simulada (equação da onda em AguaLago.cs) lida de _MapaOndulacao: altura no vértice, normal no pixel
// - Cor pela espessura de água atravessada pelo olhar (profundidade da cena - profundidade da superfície):
//   rasa = clara/esverdeada e transparente, funda = escura; espuma onde a água encosta em algo
// - Reflexo do ambiente (sonda/céu) com Fresnel de Schlick (F0 = 0,02 da água) e brilho especular do sol (GGX)
Shader "PipaVerse/AguaLago"
{
    Properties
    {
        _CorRasa ("Cor rasa", Color) = (0.32, 0.52, 0.42, 1)
        _CorFunda ("Cor funda", Color) = (0.04, 0.14, 0.13, 1)
        _ProfCor ("Espessura até a cor funda (m)", Float) = 1.4
        _ProfOpaca ("Espessura até ficar opaca (m)", Float) = 1.1
        _AlfaMin ("Transparência mínima", Range(0, 1)) = 0.12
        _MapaNormal ("Normal da água", 2D) = "bump" {}
        _EscalaNormal1 ("Escala normal 1 (m por repetição)", Float) = 7
        _EscalaNormal2 ("Escala normal 2 (m por repetição)", Float) = 2.3
        _VelNormal1 ("Velocidade normal 1 (m/s)", Vector) = (0.18, 0.07, 0, 0)
        _VelNormal2 ("Velocidade normal 2 (m/s)", Vector) = (-0.09, 0.14, 0, 0)
        _ForcaNormal ("Força do normal", Range(0, 2)) = 0.55
        _Suavidade ("Suavidade", Range(0, 1)) = 0.96
        _CorEspuma ("Cor da espuma", Color) = (0.92, 0.95, 0.93, 1)
        _ProfEspuma ("Faixa de espuma (m)", Float) = 0.18
        _OndaA ("Onda A (dir xz, inclinação, comprimento m)", Vector) = (1, 0.35, 0.08, 7)
        _OndaB ("Onda B", Vector) = (0.3, 1, 0.06, 4.3)
        _OndaC ("Onda C", Vector) = (-0.7, 0.6, 0.05, 2.7)
        _MapaOndulacao ("Ondulação simulada (altura m)", 2D) = "black" {}
        _AreaOndulacao ("Área da ondulação (xmin, zmin, 1/largura, 1/profundidade)", Vector) = (0, 0, 1, 1)
        _TexelOndulacao ("Célula da ondulação (m)", Float) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "AguaForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CorRasa, _CorFunda, _CorEspuma;
                float _ProfCor, _ProfOpaca, _AlfaMin;
                float4 _MapaNormal_ST;
                float _EscalaNormal1, _EscalaNormal2, _ForcaNormal, _Suavidade, _ProfEspuma;
                float4 _VelNormal1, _VelNormal2;
                float4 _OndaA, _OndaB, _OndaC;
                float4 _AreaOndulacao;
                float _TexelOndulacao;
            CBUFFER_END

            TEXTURE2D(_MapaNormal);     SAMPLER(sampler_MapaNormal);
            TEXTURE2D(_MapaOndulacao);  SAMPLER(sampler_MapaOndulacao);

            struct Atributos { float4 posicaoOS : POSITION; float2 uv : TEXCOORD0; };
            struct Variaveis
            {
                float4 posicaoCS : SV_POSITION;
                float3 posicaoWS : TEXCOORD0;
                float3 normalWS  : TEXCOORD1;
                float4 tela      : TEXCOORD2;
                float  neblina   : TEXCOORD3;
            };

            // Gerstner: devolve deslocamento; acumula tangente e binormal para a normal analítica
            float3 Gerstner(float4 onda, float3 p, inout float3 tangente, inout float3 binormal)
            {
                float k = 2.0 * PI / onda.w;
                float c = sqrt(9.8 / k);                 // velocidade de fase em água funda (as ondas de vento curtas)
                float2 d = normalize(onda.xy);
                float f = k * (dot(d, p.xz) - c * _Time.y);
                float a = onda.z / k;
                tangente += float3(-d.x * d.x * (onda.z * sin(f)), d.x * (onda.z * cos(f)), -d.x * d.y * (onda.z * sin(f)));
                binormal += float3(-d.x * d.y * (onda.z * sin(f)), d.y * (onda.z * cos(f)), -d.y * d.y * (onda.z * sin(f)));
                return float3(d.x * (a * cos(f)), a * sin(f), d.y * (a * cos(f)));
            }

            float2 UVOndulacao(float3 p) { return float2((p.x - _AreaOndulacao.x) * _AreaOndulacao.z, (p.z - _AreaOndulacao.y) * _AreaOndulacao.w); }

            Variaveis vert(Atributos e)
            {
                Variaveis s;
                float3 p = TransformObjectToWorld(e.posicaoOS.xyz);
                float3 t = float3(1, 0, 0), b = float3(0, 0, 1);
                float3 desl = Gerstner(_OndaA, p, t, b) + Gerstner(_OndaB, p, t, b) + Gerstner(_OndaC, p, t, b);
                p += desl;
                p.y += SAMPLE_TEXTURE2D_LOD(_MapaOndulacao, sampler_MapaOndulacao, UVOndulacao(p), 0).r;
                s.posicaoWS = p;
                s.normalWS = normalize(cross(b, t));
                s.posicaoCS = TransformWorldToHClip(p);
                s.tela = ComputeScreenPos(s.posicaoCS);
                s.neblina = ComputeFogFactor(s.posicaoCS.z);
                return s;
            }

            float3 NormalMapa(float2 uv)
            {
                float3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, uv), _ForcaNormal);
                return float3(n.x, n.z, n.y);              // espaço tangente (x, y) -> mundo (x, z), cima = y
            }

            half4 frag(Variaveis e) : SV_Target
            {
                float3 p = e.posicaoWS;
                // ---- normal: Gerstner + ondulação simulada (gradiente da altura) + dois mapas andando (vento)
                float2 uvO = UVOndulacao(p);
                float2 du = float2(_AreaOndulacao.z, 0) * _TexelOndulacao, dv = float2(0, _AreaOndulacao.w) * _TexelOndulacao;
                float hx = SAMPLE_TEXTURE2D(_MapaOndulacao, sampler_MapaOndulacao, uvO + du).r - SAMPLE_TEXTURE2D(_MapaOndulacao, sampler_MapaOndulacao, uvO - du).r;
                float hz = SAMPLE_TEXTURE2D(_MapaOndulacao, sampler_MapaOndulacao, uvO + dv).r - SAMPLE_TEXTURE2D(_MapaOndulacao, sampler_MapaOndulacao, uvO - dv).r;
                float3 nOnd = normalize(float3(-hx / (2 * _TexelOndulacao), 1, -hz / (2 * _TexelOndulacao)));
                float3 n1 = NormalMapa(p.xz / _EscalaNormal1 + _VelNormal1.xy * _Time.y / _EscalaNormal1);
                float3 n2 = NormalMapa(p.xz / _EscalaNormal2 + _VelNormal2.xy * _Time.y / _EscalaNormal2);
                // soma das perturbações em torno de 'cima' (cada termo tem y ~ 1)
                float3 n = normalize(e.normalWS + nOnd + n1 + n2 * 0.7 - float3(0, 2.7, 0));
                n = normalize(float3(n.x, max(n.y, 0.2), n.z));

                // ---- espessura de água atrás deste pixel
                float2 uvTela = e.tela.xy / e.tela.w;
                float profCena = LinearEyeDepth(SampleSceneDepth(uvTela), _ZBufferParams);
                float profSup = e.tela.w;
                float espessura = max(0.0, profCena - profSup);
                float3 V = normalize(GetWorldSpaceViewDir(p));
                float vertical = espessura * saturate(abs(V.y));          // lâmina de água (m) aproximada sob o pixel

                float tCor = 1.0 - exp(-espessura / max(_ProfCor, 0.01));
                float3 corAgua = lerp(_CorRasa.rgb, _CorFunda.rgb, tCor);
                float alfa = lerp(_AlfaMin, 1.0, 1.0 - exp(-espessura / max(_ProfOpaca, 0.01)));

                // ---- luz
                float4 coordSombra = TransformWorldToShadowCoord(p);
                Light sol = GetMainLight(coordSombra);
                float sombra = sol.shadowAttenuation;
                float NdotL = saturate(dot(n, sol.direction));
                float3 ambiente = SampleSH(n);
                float3 difusa = corAgua * (ambiente + sol.color * NdotL * 0.35 * sombra);

                float rugPerc = 1.0 - _Suavidade;
                float3 R = reflect(-V, n);
                float3 reflexo = GlossyEnvironmentReflection(R, p, rugPerc, 1.0);
                float cosV = saturate(dot(n, V));
                float F = 0.02 + 0.98 * pow(1.0 - cosV, 5.0);

                float rug = max(rugPerc * rugPerc, 0.002);
                float3 H = normalize(sol.direction + V);
                float NdotH = saturate(dot(n, H));
                float d = NdotH * NdotH * (rug * rug - 1.0) + 1.0;
                float ggx = rug * rug / (PI * d * d + 1e-5);
                float3 especular = sol.color * ggx * F * NdotL * sombra * 0.25;

                // ---- espuma na borda (onde a água encosta em parede, pedra, pernas)
                // 07/10/2026: em praia rasa e plana a faixa de 18 cm virava manchas grandes com o contorno dos triângulos do chão e a
                // onda única desenhava uma linha regular; agora faixa fina, quebrada por ruído em duas escalas e meio transparente
                float2 uvE = p.xz / 1.7 + _VelNormal2.xy * _Time.y * 0.3;
                float ruido = SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, uvE).r;
                float ruido2 = SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, p.xz / 9.3 - _VelNormal1.xy * _Time.y * 0.05).g;
                float borda = saturate(1.0 - vertical / max(_ProfEspuma * 0.45, 0.01));
                float espuma = saturate(borda * borda * 1.3 - (1.0 - ruido) * 1.0) * smoothstep(0.35, 0.75, ruido2) * 0.55;

                float3 cor = lerp(difusa, reflexo, F) + especular;
                cor = lerp(cor, _CorEspuma.rgb * (ambiente + sol.color * 0.6), espuma);
                alfa = saturate(max(alfa, F) + espuma * 0.8);
                cor = MixFog(cor, e.neblina);
                return half4(cor, alfa);
            }
            ENDHLSL
        }

        // 18/10/2026: a superfície vista DE BAIXO (mergulhando). Antes só havia a face de cima e, olhando para cima dentro do lago,
        // via-se o céu como se não houvesse água. Aqui: janela de Snell (dentro de ~48,6° da vertical o céu passa, refratado e claro;
        // fora dela a reflexão total devolve a cor da água funda, espelhada e ondulando). A neblina da água é do AguaTela.
        Pass
        {
            Name "AguaPorBaixo"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CorRasa, _CorFunda, _CorEspuma;
                float _ProfCor, _ProfOpaca, _AlfaMin;
                float4 _MapaNormal_ST;
                float _EscalaNormal1, _EscalaNormal2, _ForcaNormal, _Suavidade, _ProfEspuma;
                float4 _VelNormal1, _VelNormal2;
                float4 _OndaA, _OndaB, _OndaC;
                float4 _AreaOndulacao;
                float _TexelOndulacao;
            CBUFFER_END

            TEXTURE2D(_MapaNormal);     SAMPLER(sampler_MapaNormal);
            TEXTURE2D(_MapaOndulacao);  SAMPLER(sampler_MapaOndulacao);

            struct Atributos { float4 posicaoOS : POSITION; float2 uv : TEXCOORD0; };
            struct Variaveis
            {
                float4 posicaoCS : SV_POSITION;
                float3 posicaoWS : TEXCOORD0;
                float3 normalWS  : TEXCOORD1;
            };

            float3 Gerstner(float4 onda, float3 p, inout float3 tangente, inout float3 binormal)
            {
                float k = 2.0 * PI / onda.w;
                float c = sqrt(9.8 / k);
                float2 d = normalize(onda.xy);
                float f = k * (dot(d, p.xz) - c * _Time.y);
                float a = onda.z / k;
                tangente += float3(-d.x * d.x * (onda.z * sin(f)), d.x * (onda.z * cos(f)), -d.x * d.y * (onda.z * sin(f)));
                binormal += float3(-d.x * d.y * (onda.z * sin(f)), d.y * (onda.z * cos(f)), -d.y * d.y * (onda.z * sin(f)));
                return float3(d.x * (a * cos(f)), a * sin(f), d.y * (a * cos(f)));
            }

            float2 UVOndulacao(float3 p) { return float2((p.x - _AreaOndulacao.x) * _AreaOndulacao.z, (p.z - _AreaOndulacao.y) * _AreaOndulacao.w); }

            Variaveis vert(Atributos e)
            {
                Variaveis s;
                float3 p = TransformObjectToWorld(e.posicaoOS.xyz);
                float3 t = float3(1, 0, 0), b = float3(0, 0, 1);
                float3 desl = Gerstner(_OndaA, p, t, b) + Gerstner(_OndaB, p, t, b) + Gerstner(_OndaC, p, t, b);
                p += desl;
                p.y += SAMPLE_TEXTURE2D_LOD(_MapaOndulacao, sampler_MapaOndulacao, UVOndulacao(p), 0).r;
                s.posicaoWS = p;
                s.normalWS = normalize(cross(b, t));
                s.posicaoCS = TransformWorldToHClip(p);
                return s;
            }

            float3 NormalMapa(float2 uv)
            {
                float3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, uv), _ForcaNormal);
                return float3(n.x, n.z, n.y);
            }

            half4 frag(Variaveis e) : SV_Target
            {
                float3 p = e.posicaoWS;
                float3 n1 = NormalMapa(p.xz / _EscalaNormal1 + _VelNormal1.xy * _Time.y / _EscalaNormal1);
                float3 n2 = NormalMapa(p.xz / _EscalaNormal2 + _VelNormal2.xy * _Time.y / _EscalaNormal2);
                float3 n = normalize(e.normalWS + n1 + n2 * 0.7 - float3(0, 1.7, 0));       // normal para CIMA
                n = normalize(float3(n.x * 0.45, max(n.y, 0.2), n.z * 0.45));                // ondulação leve: a janela fica redonda
                float3 olhar = normalize(p - _WorldSpaceCameraPos);                          // raio subindo até a superfície
                float c = dot(olhar, n);                                                     // cosseno com a normal (de baixo)
                // janela de Snell: cos crítico = sqrt(1 - (1/1,333)^2) = 0,661
                float janela = smoothstep(0.60, 0.72, c);
                float3 refr = refract(olhar, -n, 1.333);
                if (dot(refr, refr) < 1e-4) refr = float3(0, 1, 0);
                Light sol = GetMainLight();
                float3 ceu = GlossyEnvironmentReflection(normalize(refr), p, 0.05, 1.0);
                float sobeSol = saturate(sol.direction.y * 1.4 + 0.1);
                ceu += sol.color * pow(saturate(dot(normalize(refr), sol.direction)), 180.0) * 4.0 * sobeSol;  // o sol visto de baixo
                // fora da janela: espelho da água funda (reflexão total), mais claro onde a onda pega luz
                float3 luz = SampleSH(float3(0, 1, 0)) + sol.color * sobeSol * 0.35;
                float3 espelho = lerp(_CorFunda.rgb, _CorRasa.rgb, 0.35 + 0.35 * saturate(n.y * 2.0 - 1.4)) * luz;
                float borda = 1.0 - saturate(abs(c - 0.66) / 0.05);                          // anel brilhante na borda da janela
                float3 cor = lerp(espelho, ceu, janela) + luz * borda * 0.25;
                float alfa = lerp(0.96, 0.45, janela);                                       // pela janela aparece o mundo de cima
                return half4(cor, alfa);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
