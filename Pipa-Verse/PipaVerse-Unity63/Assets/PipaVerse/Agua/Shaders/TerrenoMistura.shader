// 24/11/2026 (P08, chão lavado/azulado na máquina fraca): névoa POR PIXEL, como o URP/Lit (_FOG_FRAGMENT). Antes era por vértice
// e saturada no vértice: em triângulo grande (LN 340 m, praça 212 m, campão 94 m) com a névoa curta da Baixa/Mínimo (43–108 m) o chão
// perto do jogador ficava com a cor da névoa enquanto rua/calçada (Lit) não. Só a linha do MixFog mudou.
// Chão misturado do lago/riacho (Reelo City, 05/10/2026).
// Quatro texturas em coordenadas de mundo (XZ) misturadas pela cor do vértice exportada do Blender (atributo "Mistura"):
//   R = terra de barranco, G = areia úmida, B = cascalho/lodo, grama = 1 - R - G - B.
// A mistura usa a luminância de cada textura como "altura" (height blend), então a transição vira manchas e pedrinhas, não degradê liso.
// Areia e cascalho perto da água ficam mais escuros e brilhantes (molhados). Iluminação PBR do URP (sol, sombras, luzes extras, névoa).
// 07/10/2026 (Eduardo: "bordas de terra do lago serrilhadas, degradê e curvas suaves"): perto da água a mistura vem do campo de
// distância _Campo (tools/malha/lago_campo.py, 0,25 m, lido por pixel), não da cor do vértice — lodo na beira, areia, terra e grama
// em faixas contínuas com bordas orgânicas (a própria textura desloca a distância). Longe (> 13 m) volta a cor do vértice.
Shader "PipaVerse/TerrenoMistura"
{
    Properties
    {
        _Grama ("Grama", 2D) = "white" {}
        _GramaN ("Grama normal", 2D) = "bump" {}
        _Terra ("Terra", 2D) = "white" {}
        _TerraN ("Terra normal", 2D) = "bump" {}
        _Areia ("Areia", 2D) = "white" {}
        _AreiaN ("Areia normal", 2D) = "bump" {}
        _Cascalho ("Cascalho", 2D) = "white" {}
        _CascalhoN ("Cascalho normal", 2D) = "bump" {}
        _Escalas ("Metros por repetição (grama, terra, areia, cascalho)", Vector) = (4, 3, 2.5, 1.5)
        _Contraste ("Contraste da mistura", Range(0, 1)) = 0.45
        _ForcaNormal ("Força do relevo", Range(0, 2)) = 0.8
        _Molhado ("Escurecer molhado", Range(0, 1)) = 0.35
        _Suavidade ("Suavidade seca", Range(0, 1)) = 0.08
        _TintaTerra ("Tinta da terra", Color) = (0.82, 0.74, 0.66, 1)
        _TintaAreia ("Tinta da areia", Color) = (0.78, 0.74, 0.68, 1)
        _Campo ("Distância até a água (16 bits)", 2D) = "white" {}
        _CampoRet ("Campo: x0, z0, largura, profundidade (m)", Vector) = (-290, -500, 370, 400)
        _CampoMax ("Campo: distância máxima (m)", Float) = 32
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            // 04/12/2026: _FORWARD_PLUS (obsoleto no Unity 6.3) saía da build e o shader ficava "not supported on this GPU" (chão sem textura
            // só no jogo compilado); igual ao ChaoTerraGrama, que funciona na build
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Grama); TEXTURE2D(_GramaN); TEXTURE2D(_Terra); TEXTURE2D(_TerraN);
            TEXTURE2D(_Areia); TEXTURE2D(_AreiaN); TEXTURE2D(_Cascalho); TEXTURE2D(_CascalhoN);
            TEXTURE2D(_Campo); SAMPLER(sampler_Campo);
            SAMPLER(sampler_Grama);
            CBUFFER_START(UnityPerMaterial)
                float4 _Grama_ST, _GramaN_ST, _Terra_ST, _TerraN_ST, _Areia_ST, _AreiaN_ST, _Cascalho_ST, _CascalhoN_ST;
                float4 _Escalas; float _Contraste, _ForcaNormal, _Molhado, _Suavidade; float4 _TintaTerra, _TintaAreia;
                float4 _Campo_ST, _CampoRet; float _CampoMax;
            CBUFFER_END

            struct Atrib { float4 pos : POSITION; float3 n : NORMAL; float4 cor : COLOR; };
            struct Vary { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 cor : TEXCOORD2; float fog : TEXCOORD3; };

            Vary vert(Atrib a)
            {
                Vary v; v.ws = TransformObjectToWorld(a.pos.xyz); v.n = TransformObjectToWorldNormal(a.n);
                v.pos = TransformWorldToHClip(v.ws); v.cor = a.cor; v.fog = ComputeFogFactor(v.pos.z); return v;
            }

            float Lum(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

            half4 frag(Vary i) : SV_Target
            {
                float2 xz = i.ws.xz;
                float2 u0 = xz / _Escalas.x, u1 = xz / _Escalas.y, u2 = xz / _Escalas.z, u3 = xz / _Escalas.w;
                float3 a0 = SAMPLE_TEXTURE2D(_Grama, sampler_Grama, u0).rgb;
                float3 a1 = SAMPLE_TEXTURE2D(_Terra, sampler_Grama, u1).rgb;
                a1 = lerp(Lum(a1).xxx, a1, 0.55) * _TintaTerra.rgb;                     // terra menos vermelha
                float3 a2 = SAMPLE_TEXTURE2D(_Areia, sampler_Grama, u2).rgb * _TintaAreia.rgb;
                float3 a3 = SAMPLE_TEXTURE2D(_Cascalho, sampler_Grama, u3).rgb;
                float wt = saturate(i.cor.r), wa = saturate(i.cor.g), wc = saturate(i.cor.b);
                // campo de distância até a água: faixas contínuas lodo -> areia -> terra -> grama (na área do campo só ele manda;
                // a cor de vértice antiga ali era a faixa de terra em degraus)
                float2 uc = (xz - _CampoRet.xy) / _CampoRet.zw;
                if (all(uc > 0.0) && all(uc < 1.0))
                {
                    float dist = SAMPLE_TEXTURE2D(_Campo, sampler_Campo, uc).r * _CampoMax;
                    // ruído grosso (texturas em escala grande) para bordas orgânicas e manchas
                    float r1 = Lum(SAMPLE_TEXTURE2D(_Terra, sampler_Grama, xz / 23.0).rgb) - 0.45;
                    float r2 = Lum(SAMPLE_TEXTURE2D(_Grama, sampler_Grama, xz / 41.0).rgb) - 0.40;
                    float dd = dist + (Lum(a1) - 0.45) * 1.2 + r1 * 3.0 + r2 * 4.0;
                    float mancha = smoothstep(-0.06, 0.08, r2 + r1 * 0.6);                          // onde a terra aparece (manchas)
                    float fc = 1.0 - smoothstep(0.2, 1.6, dd);                                       // lodo/cascalho molhado na beira
                    float fa = smoothstep(0.2, 1.6, dd) * (1.0 - smoothstep(2.4, 5.0, dd));          // areia
                    float ft = smoothstep(2.4, 5.0, dd) * (1.0 - smoothstep(5.5, 12.0, dd)) * lerp(0.25, 1.0, mancha);   // terra em manchas
                    float2 borda = min(uc, 1.0 - uc) * _CampoRet.zw;                                 // metros até a borda do campo
                    float f = smoothstep(0.0, 8.0, min(borda.x, borda.y));
                    wc = lerp(wc, fc, f); wa = lerp(wa, fa, f); wt = lerp(wt, ft, f);
                }
                float wg = saturate(1 - wt - wa - wc);
                // height blend: cada camada "sobe" pela própria luminância; só as de cima aparecem
                float4 w = float4(wg, wt, wa, wc);
                float4 h = float4(Lum(a0), Lum(a1), Lum(a2), Lum(a3));
                float4 b = w + h * _Contraste * step(0.001, w);
                float topo = max(max(b.x, b.y), max(b.z, b.w)) - 0.18;
                float4 k = max(b - topo, 0) * step(0.001, w); k /= max(dot(k, 1), 1e-4);
                float3 alb = a0 * k.x + a1 * k.y + a2 * k.z + a3 * k.w;
                float3 n0 = UnpackNormal(SAMPLE_TEXTURE2D(_GramaN, sampler_Grama, u0));
                float3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_TerraN, sampler_Grama, u1));
                float3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_AreiaN, sampler_Grama, u2));
                float3 n3 = UnpackNormal(SAMPLE_TEXTURE2D(_CascalhoN, sampler_Grama, u3));
                float3 nt = n0 * k.x + n1 * k.y + n2 * k.z + n3 * k.w;
                float3 nv = normalize(i.n);
                float3 nws = normalize(nv + float3(nt.x, 0, nt.y) * _ForcaNormal);       // projeção de cima (XZ): tangente = X, bitangente = Z
                float molhado = saturate(k.z * 0.8 + k.w);
                alb *= lerp(1.0, 1.0 - _Molhado, molhado);

                InputData d = (InputData)0;
                d.positionWS = i.ws; d.normalWS = nws; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(nws);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.alpha = 1; s.metallic = 0; s.occlusion = 1; s.normalTS = float3(0, 0, 1);
                s.smoothness = lerp(_Suavidade, 0.55, molhado);
                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, InitializeInputDataFog(float4(i.ws, 1.0), i.fog));   // névoa por pixel (P08)
                return c;
            }
            ENDHLSL
        }
        // 06/12/2026 (Eduardo: "o mapa todo sem a textura de terra e grama" na compilação): os UsePass do Lit (SHADOWCASTER/DEPTHONLY/
        // DEPTHNORMALS) invalidavam este shader no jogo compilado — o ShadowCaster do Lit sai com 0 variantes no Direct3D 11 (sombras
        // desligadas) e o Unity caía no FallBack Lit SEM textura (chão branco iluminado = bege). Passadas próprias, como o ChaoNatural
        // e o PisoPraca, que aparecem certos no jogo compilado. Sem ShadowCaster (o do Lit nem existe na build; o chão não projeta sombra).
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); s.pos = TransformObjectToHClip(e.pos.xyz); return s; }
            half frag(V e) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 nw : TEXCOORD0; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); s.pos = TransformObjectToHClip(e.pos.xyz); s.nw = TransformObjectToWorldNormal(e.normal); return s; }
            half4 frag(V e) : SV_Target { return half4(normalize(e.nw), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
