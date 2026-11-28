// 24/11/2026 (P08, chão lavado/azulado na máquina fraca): névoa POR PIXEL, como o URP/Lit (_FOG_FRAGMENT). Antes era por vértice
// e saturada no vértice: em triângulo grande (LN 340 m, praça 212 m, campão 94 m) com a névoa curta da Baixa/Mínimo (43–108 m) o chão
// perto do jogador ficava com a cor da névoa enquanto rua/calçada (Lit) não. Só a linha do MixFog mudou.
// 23/11/2026 (P02b) — piso da Praça do Vento: o INTERTRAVADO de antes do t10 (foto _BaseMap pela UV da malha, como o URP Lit de antes,
// brilho 0,12) em toda a praça, e a TERRA BATIDA do t10 (ChaoNatural modo terra) só onde a máscara _Mascara manda (a faixa em volta do
// campão que o Eduardo pediu em 12/11: "a terra não parece terra"). Máscara em XZ do mundo: _MascaraCaixa = (x0, z0, 1/largura, 1/altura);
// a borda é quebrada pelo mesmo ruído do chão natural. Fora da caixa = intertravado. Cópia do ChaoNatural.shader (que não muda).
// --- texto original do ChaoNatural:
// 12/11/2026 (t10) — chão natural do campão da Praça do Vento (grama de campo) e da terra batida em volta. Toda a lógica de cor
// está em ChaoNatural.hlsl (também usada pela grama 3D). Projeção de cima em metros do mundo: não depende da UV da malha.
// _BaseMap/_BaseColor/_Smoothness ficam com os nomes do Lit: _BaseMap é só para a cidade distante (WebSetores lê a foto pela UV),
// _BaseColor/_Smoothness são o que a chuva (ChuvaChao) escurece e deixa lisa na terra. Sem sombra projetada (chão plano).
Shader "PipaVerse/PisoPraca"
{
    Properties
    {
        _BaseMap ("Intertravado (UV da malha; também a cidade distante)", 2D) = "white" {}
        _Mascara ("Máscara da terra (R, XZ do mundo)", 2D) = "black" {}
        _MascaraCaixa ("Caixa da máscara (x0, z0, 1/larg, 1/alt)", Vector) = (620, -50, 0.0033333, 0.0055556)
        _MascaraRuido ("Borda quebrada pelo ruído", Range(0, 1)) = 0.35
        _PavSuav ("Brilho do intertravado", Range(0, 1)) = 0.12
        _BaseColor ("Tinta geral (a chuva escurece)", Color) = (1, 1, 1, 1)
        _Smoothness ("Brilho mínimo (a chuva sobe)", Range(0, 1)) = 0
        [Header(Grama)]
        _GramaA ("Grama A (cor)", 2D) = "white" {}
        [Normal] _GramaA_N ("Grama A (normal)", 2D) = "bump" {}
        _GramaB ("Grama B (cor, manchas)", 2D) = "white" {}
        _TintaA ("Tinta grama A", Color) = (1, 1, 1, 1)
        _TintaB ("Tinta grama B", Color) = (1, 1, 1, 1)
        _GramaM ("Metros por repetição da grama", Float) = 2.4
        _MisturaB ("Quanto da grama B nas manchas", Range(0, 1)) = 0.5
        _SecoForca ("Partes secas (amareladas)", Range(0, 1)) = 0.5
        _SecoLimiar ("Limiar do seco", Range(0, 1)) = 0.55
        _VarBrilho ("Variação claro/escuro", Range(0, 0.5)) = 0.12
        _GastoLimiar ("Limiar do gasto (maior = menos terra)", Range(0, 1.2)) = 0.72
        _GastoForca ("Força do gasto", Range(0, 1)) = 1
        [Header(Transicao e terra)]
        _Trans ("Terra com capim (cor)", 2D) = "white" {}
        [Normal] _Trans_N ("Terra com capim (normal)", 2D) = "bump" {}
        _TintaTrans ("Tinta terra com capim", Color) = (1, 1, 1, 1)
        _TransM ("Metros por repetição (terra com capim)", Float) = 2.8
        _Terra ("Terra batida (cor)", 2D) = "white" {}
        [Normal] _Terra_N ("Terra batida (normal)", 2D) = "bump" {}
        _TerraM ("Metros por repetição da terra", Float) = 2.2
        _TerraClara ("Terra clara (poeira)", Color) = (1.1, 1, 0.9, 1)
        _TerraEscura ("Terra escura (compactada)", Color) = (0.85, 0.72, 0.6, 1)
        _InvasaoLimiar ("Limiar do capim na terra (maior = menos)", Range(0, 1.2)) = 0.8
        [Header(Comum)]
        _Ruido ("Ruído (linear, RGBA)", 2D) = "gray" {}
        _MacroM ("Metros do ruído macro", Float) = 75
        _MesoM ("Metros do ruído médio", Float) = 19
        _NormalForca ("Força do relevo", Range(0, 2)) = 1
        _SuavGrama ("Brilho da grama", Range(0, 1)) = 0.06
        _SuavTerra ("Brilho da terra", Range(0, 1)) = 0.14
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "ChaoNaturalParams.hlsl"
        CBUFFER_START(UnityPerMaterial)
            CHAO_NATURAL_PARAMS
            float4 _MascaraCaixa; half _MascaraRuido; half _PavSuav;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ChaoNatural.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Mascara); SAMPLER(sampler_Mascara);

            struct A { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float fog : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(s);
                s.ws = TransformObjectToWorld(e.pos.xyz); s.nw = TransformObjectToWorldNormal(e.normal);
                s.pos = TransformWorldToHClip(s.ws); s.fog = ComputeFogFactor(s.pos.z); s.uv = e.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return s;
            }

            half4 frag(V e) : SV_Target
            {
                float2 p = e.ws.xz;
                ChaoRuido n = ChaoRuidos(p);
                half3 alb; half3 nts; half suav;
                // terra do t10 (igual ao ChaoNatural no modo terra)
                half inv; half3 aT = ChaoTerraCor(p, n, inv);
                half3 nT = UnpackNormalScale(CHAO_S(_Terra_N, p / _TerraM), _NormalForca);
                half3 nC = UnpackNormalScale(CHAO_S(_Trans_N, p / _TransM + 0.43), _NormalForca);
                half3 ntT = normalize(lerp(nT, nC, inv)); half sT = lerp(_SuavTerra, _SuavGrama, inv);
                // intertravado de antes (URP Lit: foto pela UV, liso)
                half3 aP = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, e.uv).rgb;
                // máscara (fora da caixa = 0) com a borda quebrada pelo ruído
                float2 mu = (p - _MascaraCaixa.xy) * _MascaraCaixa.zw;
                half mk = (all(mu >= 0) && all(mu <= 1)) ? SAMPLE_TEXTURE2D(_Mascara, sampler_Mascara, mu).r : 0;
                half k = smoothstep(0.4, 0.6, mk + (n.r2.a - 0.5) * _MascaraRuido * (mk * (1 - mk) * 4));
                alb = lerp(aP, aT, k); nts = normalize(lerp(half3(0, 0, 1), ntT, k)); suav = lerp(_PavSuav, sT, k);
                alb *= _BaseColor.rgb;
                float3 ng = normalize(e.nw);
                float3 nw = normalize(ng * nts.z + float3(nts.x, 0, nts.y));

                InputData d = (InputData)0;
                d.positionWS = e.ws; d.normalWS = nw; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(e.ws);
                d.shadowCoord = TransformWorldToShadowCoord(e.ws); d.fogCoord = e.fog; d.bakedGI = SampleSH(nw);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(e.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.alpha = 1; s.metallic = 0; s.occlusion = 1; s.normalTS = half3(0, 0, 1);
                s.smoothness = max(suav, _Smoothness);
                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, InitializeInputDataFog(float4(e.ws, 1.0), e.fog));   // névoa por pixel (P08)
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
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
            struct A { float4 pos : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 nw : TEXCOORD0; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); s.pos = TransformObjectToHClip(e.pos.xyz); s.nw = TransformObjectToWorldNormal(e.normal); return s; }
            half4 frag(V e) : SV_Target { return half4(normalize(e.nw), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
