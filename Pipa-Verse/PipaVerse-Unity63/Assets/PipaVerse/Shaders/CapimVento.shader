// G1 (20/10/2026) — capim alto e grama baixa da Laje Nova, desenhados por VegetacaoChao (Graphics.RenderMeshInstanced).
// Malha de lâminas de verdade (sem cartão com alpha): cada lâmina é uma fita curva afinando até a ponta.
//   POSITION = ponto da linha central da lâmina; TANGENT.xyz = meia largura (vetor lateral); UV.x = lado (−1/+1), UV.y = posição ao longo
//   da lâmina (0 base, 1 ponta); COLOR.r = altura relativa (0 chão, 1 topo da touceira), COLOR.g = fase, COLOR.b = secura sorteada.
// - Vento: a ponta balança (duas frequências + rajada que corre pelo terreno na direção _PV_VentoDir), a base não sai do lugar.
// - Lâmina nunca fica mais fina que ~0,7 pixel (de longe ela engrossa um pouco em vez de piscar/serrilhar).
// - Cor: verde x palha seca por touceira (ruído de mundo + sorteio), ponta mais seca, base escurecida (oclusão entre as folhas),
//   luz atravessando a folha contra o sol (translucidez). PBR do URP (sol, sombras, luzes extras, névoa).
Shader "PipaVerse/CapimVento"
{
    Properties
    {
        _VerdeEscuro ("Verde escuro", Color) = (0.15, 0.21, 0.06, 1)
        _VerdeClaro ("Verde claro", Color) = (0.42, 0.48, 0.16, 1)
        _SecoEscuro ("Palha escura", Color) = (0.42, 0.35, 0.18, 1)
        _SecoClaro ("Palha clara", Color) = (0.76, 0.67, 0.43, 1)
        _Secura ("Quanto seco", Range(0, 1)) = 0.45
        _Balanco ("Balanço na ponta (m)", Float) = 0.09
        _VelBalanco ("Velocidade do balanço", Float) = 1.0
        _Translucidez ("Translucidez", Range(0, 1)) = 0.45
        _Suavidade ("Suavidade", Range(0, 1)) = 0.28
        _OcBase ("Escuro na base", Range(0, 1)) = 0.40
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _VerdeEscuro, _VerdeClaro, _SecoEscuro, _SecoClaro;
            float _Secura, _Balanco, _VelBalanco, _Translucidez, _Suavidade, _OcBase;
        CBUFFER_END
        float4 _PV_VentoDir;   // xz = direção (normalizada), w = força 0..2 (global, VegetacaoChao)

        struct A { float4 pos : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; float4 cor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

        float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        float RuidoV(float2 p)
        {
            float2 i = floor(p), f = frac(p); float2 u = f * f * (3 - 2 * f);
            return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), u.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), u.x), u.y);
        }

        // posição de mundo da lâmina com vento e largura mínima em pixel; devolve também a normal de mundo
        float3 Lamina(A e, out float3 nw, out float3 basew)
        {
            float4x4 M = GetObjectToWorldMatrix();
            basew = float3(M._m03, M._m13, M._m23);
            float altura = length(float3(M._m01, M._m11, M._m21));          // escala vertical da touceira
            float3 pc = TransformObjectToWorld(e.pos.xyz);
            float3 lado = mul((float3x3)M, e.tangent.xyz);
            nw = TransformObjectToWorldNormal(e.normal);
            // largura mínima ~0,7 px (evita lâmina sumindo/piscando de longe)
            float dist = length(pc - _WorldSpaceCameraPos);
            float px = dist / max(_ScreenParams.y * 0.5 * abs(UNITY_MATRIX_P._m11), 1.0);
            float lw = length(lado);
            lado *= clamp(px * 0.35 / max(lw, 1e-5), 1.0, 3.0);
            float3 pw = pc + lado * e.uv.x;
            // vento
            float h = saturate(e.cor.r); float fase = e.cor.g * 6.2831853;
            float t = _Time.y * _VelBalanco;
            float2 dirv = _PV_VentoDir.xz; float forca = _PV_VentoDir.w;
            float rajada = 0.55 + 0.45 * sin(t * 0.85 - dot(basew.xz, dirv) * 0.18) + 0.2 * sin(t * 2.3 + basew.x * 0.31 + basew.z * 0.17);
            float k = h * h * _Balanco * altura * forca;
            float2 d = dirv * (0.35 + rajada) * k
                     + float2(-dirv.y, dirv.x) * sin(t * 3.1 + fase + basew.z * 0.5) * k * 0.35
                     + dirv * sin(t * 4.7 + fase * 1.7) * k * 0.25;
            pw.xz += d;
            pw.y -= dot(d, d) / max(2.0 * h * altura + 0.02, 0.05);     // ao dobrar, a ponta desce (comprimento ~constante)
            nw = normalize(nw + float3(d.x, 0, d.y) * 1.5);
            return pw;
        }
        ENDHLSL

        Pass
        {
            Name "CapimForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float2 uv : TEXCOORD2; float4 cor : TEXCOORD3; float3 basew : TEXCOORD4; float fog : TEXCOORD5; };

            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e);
                float3 nw, bw; float3 pw = Lamina(e, nw, bw);
                s.ws = pw; s.nw = nw; s.basew = bw; s.uv = e.uv; s.cor = e.cor;
                s.pos = TransformWorldToHClip(pw); s.fog = ComputeFogFactor(s.pos.z);
                return s;
            }

            half4 frag(V e, bool frente : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(e.nw) * (frente ? 1.0 : -1.0);
                // touceira: tom pelo ruído do terreno (manchas secas/verdes de ~8 m) + sorteio pela posição
                float tom = saturate(0.55 * RuidoV(e.basew.xz / 8.0) + 0.45 * Hash21(e.basew.xz * 1.37));
                float seco = saturate(_Secura + (tom - 0.5) * 0.9 + (e.cor.b - 0.5) * 0.5 + e.uv.y * 0.22);
                float v = saturate(e.uv.y);
                float3 verde = lerp(_VerdeEscuro.rgb, _VerdeClaro.rgb, saturate(v * 1.2 + (e.cor.b - 0.5) * 0.4));
                float3 palha = lerp(_SecoEscuro.rgb, _SecoClaro.rgb, saturate(v * 1.1 + 0.2));
                float3 alb = lerp(verde, palha, smoothstep(0.25, 0.85, seco));
                alb *= lerp(1.0 - _OcBase, 1.0, saturate(e.cor.r * 1.6));            // base escura (folhas se fazem sombra)
                alb *= 0.9 + 0.2 * frac(e.cor.g * 7.31);                             // cada lâmina num tom
                // nervura central: a normal "dobra" para os lados (folha em V pega luz de um lado)
                float3 lado = normalize(cross(n, float3(0, 1, 0)) + 1e-4);
                n = normalize(n + lado * e.uv.x * 0.35);
                // folha fina: a luz que chega vem do céu todo; normal puxada para cima (senão a touceira fica preta com sol alto)
                n = normalize(n * 0.45 + float3(0, 0.55, 0));

                InputData d = (InputData)0;
                d.positionWS = e.ws; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(e.ws);
                d.shadowCoord = TransformWorldToShadowCoord(e.ws); d.fogCoord = e.fog; d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(e.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.alpha = 1; s.metallic = 0; s.occlusion = lerp(0.6, 1.0, saturate(e.cor.r * 1.4)); s.normalTS = float3(0, 0, 1);
                s.smoothness = _Suavidade * (0.6 + 0.4 * v);
                half4 c = UniversalFragmentPBR(d, s);
                // luz atravessando a folha (contra o sol)
                Light sol = GetMainLight(d.shadowCoord);
                float atravessa = saturate(dot(-n, sol.direction)) * 0.6 + pow(saturate(dot(-d.viewDirectionWS, sol.direction)), 4.0) * 0.6;
                c.rgb += alb * sol.color * sol.shadowAttenuation * atravessa * _Translucidez;
                c.rgb = MixFog(c.rgb, e.fog);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct V { float4 pos : SV_POSITION; };
            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e);
                float3 nw, bw; float3 pw = Lamina(e, nw, bw);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - pw);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 p = TransformWorldToHClip(ApplyShadowBias(pw, nw, ld));
                #if UNITY_REVERSED_Z
                    p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                s.pos = p; return s;
            }
            half4 frag(V e) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 pos : SV_POSITION; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); float3 nw, bw; s.pos = TransformWorldToHClip(Lamina(e, nw, bw)); return s; }
            half frag(V e) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 pos : SV_POSITION; float3 nw : TEXCOORD0; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); float3 nw, bw; s.pos = TransformWorldToHClip(Lamina(e, nw, bw)); s.nw = nw; return s; }
            half4 frag(V e, bool frente : SV_IsFrontFace) : SV_Target { return half4(normalize(e.nw) * (frente ? 1.0 : -1.0), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
