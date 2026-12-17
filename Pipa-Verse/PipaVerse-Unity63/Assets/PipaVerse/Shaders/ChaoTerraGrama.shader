// 24/11/2026 (P08, chão lavado/azulado na máquina fraca): névoa POR PIXEL, como o URP/Lit (_FOG_FRAGMENT). Antes era por vértice
// e saturada no vértice: em triângulo grande (LN 340 m, praça 212 m, campão 94 m) com a névoa curta da Baixa/Mínimo (43–108 m) o chão
// perto do jogador ficava com a cor da névoa enquanto rua/calçada (Lit) não. Só a linha do MixFog mudou.
// G1 (20/10/2026) — chão dos patamares da Laje Nova: terra batida com grama rala (Eduardo: "terra com grama rala bem realista").
// PBR grátis do ambientCG: Ground067 (terra batida avermelhada com pedrinhas) e Ground003 (terra com grama rala), 2K.
// Sem repetição visível: cada material é lido em DUAS escalas (a segunda girada) misturadas por ruído; terra x grama misturadas por
// ruído de baixa frequência + altura (luminância) da textura; variação de cor macro. Coordenadas de mundo (XZ), não depende da UV.
// _Mascara (tools/agentes_20-10/G1/py/planejar.py): R = área de capim alto (mais grama/palha no chão), G = pisado (terra batida junto
// das paredes e da rua), B = manchas. _BaseColor/_Smoothness ficam expostos para a chuva (ChuvaChao) molhar o chão.
Shader "PipaVerse/ChaoTerraGrama"
{
    Properties
    {
        _BaseColor ("Tinta (chuva escurece)", Color) = (1, 1, 1, 1)
        _Smoothness ("Molhado (chuva)", Range(0, 1)) = 0
        _TerraCor ("Terra cor", 2D) = "white" {}
        _TerraN ("Terra normal", 2D) = "bump" {}
        _TerraR ("Terra rugosidade", 2D) = "white" {}
        _GramaCor ("Grama rala cor", 2D) = "white" {}
        _GramaN ("Grama rala normal", 2D) = "bump" {}
        _GramaR ("Grama rala rugosidade", 2D) = "white" {}
        _Mascara ("Máscara (R capim, G pisado, B manchas)", 2D) = "black" {}
        _MascaraRet ("Máscara: x0, z0, largura, profundidade (m)", Vector) = (-185, 205, 350, 240)
        _Escalas ("Metros por repetição (terra perto, terra longe, grama perto, grama longe)", Vector) = (2.7, 9.1, 2.3, 7.9)
        _ForcaNormal ("Força do relevo", Range(0, 2)) = 1.0
        _Contraste ("Contraste da mistura", Range(0, 1)) = 0.5
        _GramaBase ("Grama rala base", Range(0, 1)) = 0.42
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
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_TerraCor); TEXTURE2D(_TerraN); TEXTURE2D(_TerraR);
            TEXTURE2D(_GramaCor); TEXTURE2D(_GramaN); TEXTURE2D(_GramaR);
            TEXTURE2D(_Mascara); SAMPLER(sampler_Mascara);
            SAMPLER(sampler_TerraCor);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float _Smoothness;
                float4 _TerraCor_ST, _TerraN_ST, _TerraR_ST, _GramaCor_ST, _GramaN_ST, _GramaR_ST, _Mascara_ST;
                float4 _MascaraRet, _Escalas; float _ForcaNormal, _Contraste, _GramaBase;
            CBUFFER_END

            struct Atrib { float4 pos : POSITION; float3 n : NORMAL; };
            struct Vary { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; };

            Vary vert(Atrib a)
            {
                Vary v; v.ws = TransformObjectToWorld(a.pos.xyz); v.n = TransformObjectToWorldNormal(a.n);
                v.pos = TransformWorldToHClip(v.ws); v.fog = ComputeFogFactor(v.pos.z); return v;
            }

            float Lum(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }
            float Fbm(float2 p) { return Ruido(p) * 0.55 + Ruido(p * 2.03 + 17.1) * 0.30 + Ruido(p * 4.11 + 3.7) * 0.15; }
            float2 Girar(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }

            half4 frag(Vary i) : SV_Target
            {
                float2 xz = i.ws.xz;
                float2 ut1 = xz / _Escalas.x, ut2 = Girar(xz, 0.61) / _Escalas.y + 0.37;
                float2 ug1 = Girar(xz, 1.9) / _Escalas.z, ug2 = Girar(xz, -0.83) / _Escalas.w + 0.71;
                // duas escalas de cada material, trocadas por ruído (não deixa ver o "ladrilho" de 2,7 m)
                float e1 = smoothstep(0.30, 0.70, Fbm(xz / 6.3));
                float e2 = smoothstep(0.30, 0.70, Fbm(xz / 5.1 + 9.3));
                float3 t1 = SAMPLE_TEXTURE2D(_TerraCor, sampler_TerraCor, ut1).rgb, t2 = SAMPLE_TEXTURE2D(_TerraCor, sampler_TerraCor, ut2).rgb;
                float3 g1 = SAMPLE_TEXTURE2D(_GramaCor, sampler_TerraCor, ug1).rgb, g2 = SAMPLE_TEXTURE2D(_GramaCor, sampler_TerraCor, ug2).rgb;
                float3 at = lerp(t1, t2, e1), ag = lerp(g1, g2, e2);
                float3 nt = lerp(UnpackNormal(SAMPLE_TEXTURE2D(_TerraN, sampler_TerraCor, ut1)), UnpackNormal(SAMPLE_TEXTURE2D(_TerraN, sampler_TerraCor, ut2)), e1);
                float3 ng = lerp(UnpackNormal(SAMPLE_TEXTURE2D(_GramaN, sampler_TerraCor, ug1)), UnpackNormal(SAMPLE_TEXTURE2D(_GramaN, sampler_TerraCor, ug2)), e2);
                float rt = lerp(SAMPLE_TEXTURE2D(_TerraR, sampler_TerraCor, ut1).r, SAMPLE_TEXTURE2D(_TerraR, sampler_TerraCor, ut2).r, e1);
                float rg = lerp(SAMPLE_TEXTURE2D(_GramaR, sampler_TerraCor, ug1).r, SAMPLE_TEXTURE2D(_GramaR, sampler_TerraCor, ug2).r, e2);

                // máscara do planejamento (capim / pisado)
                float2 um = (xz - _MascaraRet.xy) / _MascaraRet.zw;
                float3 mk = (all(um > 0.0) && all(um < 1.0)) ? SAMPLE_TEXTURE2D(_Mascara, sampler_Mascara, um).rgb : float3(0, 0, 0.5);
                // quanto de grama rala: ruído grande (manchas de 15–30 m) + capim (+) + pisado (−)
                float macro = Fbm(xz / 21.0);
                float wg = saturate(_GramaBase + (macro - 0.5) * 1.1 + mk.r * 1.10 - mk.g * 0.75);   // v9: sob o capim o chão é grama/palha, não terra
                // mistura por altura: a grama "sobe" pela própria luminância, a terra aparece entre as folhas
                float hb = (Lum(ag) - Lum(at)) * _Contraste;
                float k = smoothstep(0.38, 0.62, wg + hb);

                float3 alb = lerp(at, ag, k);
                // variação de cor macro: mais seco/claro x mais úmido/escuro (não fica chapado de cima)
                float v1 = Fbm(xz / 37.0 + 4.1), v2 = Ruido(xz / 11.0 + 1.3);
                alb *= lerp(0.86, 1.10, v1);
                alb = lerp(alb, alb * float3(1.08, 1.02, 0.86), saturate((v2 - 0.45) * 1.6) * 0.6);   // manchas de palha seca
                alb = lerp(alb, Lum(alb).xxx * float3(1.05, 0.92, 0.58) * 1.05, saturate(mk.r * 1.2 - 0.25) * 0.55);   // v9: palha seca caída sob o capim
                alb *= _BaseColor.rgb;
                float3 ntt = lerp(nt, ng, k);
                float rug = lerp(rt, rg, k);

                float3 nv = normalize(i.n);
                float3 nws = normalize(nv + float3(ntt.x, 0, ntt.y) * _ForcaNormal * saturate(nv.y));   // projeção de cima (XZ)
                float liso = max(1.0 - rug, _Smoothness);

                InputData d = (InputData)0;
                d.positionWS = i.ws; d.normalWS = nws; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(nws);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.alpha = 1; s.metallic = 0; s.occlusion = lerp(0.82, 1.0, saturate(Lum(alb) * 3.0)); s.normalTS = float3(0, 0, 1);
                s.smoothness = liso;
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
