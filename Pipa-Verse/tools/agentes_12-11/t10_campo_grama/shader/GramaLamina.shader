// 29/10/2026 (T09) — grama curta do campão em LÂMINAS de verdade (malha: 3 segmentos por lâmina, 5 tris, curva e afinando até a ponta),
// sem cartão e sem alfa (opaca: sem "estrela" vista de cima, sem carpete). A COR vem da própria textura do chão do campão (Grass005,
// a mesma foto, mesma escala em metros) amostrada na posição da lâmina: a lâmina nasce da cor do chão embaixo dela e clareia até a
// ponta, então grama e chão se misturam sem emenda. Normal de luz = a do chão (para cima) com um pouco da lâmina: a luz bate igual à
// do gramado. 12/11/2026 (t10): a cor do chão agora vem do mesmo ChaoNatural.hlsl do campão (grama com manchas, seco e gasto)
// e a lâmina baixa onde o chão está gasto (terra aparecendo). Some suave com a distância (a lâmina deita até o chão entre _IniDist e _FimDist). Vento igual ao do capim (COLOR.r = altura,
// COLOR.g = fase). Instâncias desenhadas pelo VegetacaoChao.
Shader "PipaVerse/GramaLamina"
{
    Properties
    {
        _Chao ("Foto do chão (a mesma do campão)", 2D) = "white" {}
        _MetrosPorRepeticao ("Metros por repetição da foto", Float) = 2.5
        _Tinta ("Tinta", Color) = (1, 1, 1, 1)
        _Base ("Escuro no pé (0–1)", Range(0, 1)) = 0.55
        _Ponta ("Claro na ponta", Range(0.5, 2)) = 1.45
        _Balanco ("Balanço no topo (m)", Float) = 0.012
        _VelBalanco ("Velocidade do balanço", Float) = 1.0
        _IniDist ("Começa a deitar (m)", Float) = 8
        _FimDist ("Some (m)", Float) = 12
        _Translucidez ("Translucidez", Range(0, 1)) = 0.3
        // t10: os mesmos do PipaVerse/ChaoNatural (copiados do material do campão)
        _GramaA ("Grama A (cor)", 2D) = "white" {}
        _GramaB ("Grama B (cor)", 2D) = "white" {}
        _Trans ("Terra com capim (cor)", 2D) = "white" {}
        _Ruido ("Ruído", 2D) = "gray" {}
        _TintaA ("Tinta grama A", Color) = (1, 1, 1, 1)
        _TintaB ("Tinta grama B", Color) = (1, 1, 1, 1)
        _TintaTrans ("Tinta terra com capim", Color) = (1, 1, 1, 1)
        _GramaM ("Metros grama", Float) = 2.4
        _MisturaB ("Grama B", Float) = 0.5
        _SecoForca ("Seco", Float) = 0.5
        _SecoLimiar ("Limiar seco", Float) = 0.55
        _VarBrilho ("Variação", Float) = 0.12
        _GastoLimiar ("Limiar gasto", Float) = 0.72
        _GastoForca ("Força gasto", Float) = 1
        _TransM ("Metros terra com capim", Float) = 2.8
        _MacroM ("Metros ruído macro", Float) = 75
        _MesoM ("Metros ruído médio", Float) = 19
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "ChaoNaturalParams.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Chao_ST; float4 _Tinta; float _MetrosPorRepeticao, _Base, _Ponta, _Balanco, _VelBalanco, _IniDist, _FimDist, _Translucidez;
            CHAO_NATURAL_PARAMS
        CBUFFER_END
        float4 _PV_VentoDir;
        TEXTURE2D(_Chao); SAMPLER(sampler_Chao);
        #define CHAO_S(t, uv) SAMPLE_TEXTURE2D_LOD(t, sampler##t, uv, 2)
        #include "ChaoNatural.hlsl"

        struct A { float4 pos : POSITION; float3 normal : NORMAL; float4 cor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

        float3 Lamina(A e, out float3 nw, out float3 basew)
        {
            float4x4 M = GetObjectToWorldMatrix();
            float3 pc = TransformObjectToWorld(e.pos.xyz);
            float h = saturate(e.cor.r);
            // pé da lâmina = o ponto dela no chão (mesmo x,z, altura do pé da instância)
            basew = float3(pc.x, M._m13, pc.z);
            float dist = length(basew - _WorldSpaceCameraPos);
            float f = saturate((_FimDist - dist) / max(0.01, _FimDist - _IniDist));
            f = f * f * (3 - 2 * f);
            f *= 1 - 0.85 * ChaoGramaGasto(basew.xz, ChaoRuidos(basew.xz));   // t10: chão gasto = capim ralo e baixo
            pc.y = M._m13 + (pc.y - M._m13) * f;
            nw = TransformObjectToWorldNormal(e.normal);
            float fase = e.cor.g * 6.2831853; float t = _Time.y * _VelBalanco;
            float2 dirv = _PV_VentoDir.xz; float forca = _PV_VentoDir.w;
            float rajada = 0.55 + 0.45 * sin(t * 0.85 - dot(basew.xz, dirv) * 0.18) + 0.2 * sin(t * 2.3 + basew.x * 0.31 + basew.z * 0.17);
            float k = h * h * _Balanco * forca * f;
            pc.xz += dirv * (0.35 + rajada) * k + float2(-dirv.y, dirv.x) * sin(t * 3.1 + fase + basew.z * 0.5) * k * 0.35;
            return pc;
        }
        ENDHLSL

        Pass
        {
            Name "LaminaForward"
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
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float3 basew : TEXCOORD2; float fog : TEXCOORD3; float h : TEXCOORD4; float var : TEXCOORD5; };
            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e);
                float3 nw, bw; float3 pw = Lamina(e, nw, bw);
                s.ws = pw; s.nw = nw; s.basew = bw; s.h = saturate(e.cor.r); s.var = e.cor.b;
                s.pos = TransformWorldToHClip(pw); s.fog = ComputeFogFactor(s.pos.z);
                return s;
            }
            half4 frag(V e) : SV_Target
            {
                // cor do chão embaixo da lâmina (mesma foto e escala do campão), clareando do pé até a ponta
                half gasto; float3 chao = ChaoGramaCor(e.basew.xz, ChaoRuidos(e.basew.xz), gasto);   // t10: mesma cor do chão natural
                float3 alb = chao * _Tinta.rgb * lerp(_Base, _Ponta, e.h * e.h * (3 - 2 * e.h));
                // 29/10 (2ª): cor variada por lâmina (COLOR.b): mais verde-escura x mais amarelada, como gramado de verdade
                alb *= lerp(float3(0.86, 0.95, 0.80), float3(1.14, 1.06, 0.84), e.var);
                float3 n = normalize(float3(0, 1, 0) * 0.75 + normalize(e.nw) * 0.25);
                InputData d = (InputData)0;
                d.positionWS = e.ws; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(e.ws);
                d.shadowCoord = TransformWorldToShadowCoord(e.ws); d.fogCoord = e.fog; d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(e.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.alpha = 1; s.metallic = 0; s.occlusion = lerp(0.5, 1.0, saturate(e.h * 1.6));   // sombra no pé da lâmina s.normalTS = float3(0, 0, 1); s.smoothness = 0.15;
                half4 c = UniversalFragmentPBR(d, s);
                Light sol = GetMainLight(d.shadowCoord);
                c.rgb += alb * sol.color * sol.shadowAttenuation * pow(saturate(dot(-d.viewDirectionWS, sol.direction)), 4.0) * 0.5 * _Translucidez * e.h;
                c.rgb = MixFog(c.rgb, e.fog);
                return half4(c.rgb, 1);
            }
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
            struct V { float4 pos : SV_POSITION; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); float3 nw, bw; s.pos = TransformWorldToHClip(Lamina(e, nw, bw)); return s; }
            half4 frag(V e) : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
