// G1 (20/10/2026) — camada de COBERTURA de perto do capim da Laje Nova: cartões cruzados com ALPHA CUTOUT (alpha test, opaco: sem blend,
// sem overdraw de transparência). Atlas = foto das próprias lâminas 3D (G1_Atlas_Touceira, render feito por g1_atlas.cs).
// Só até _FimDist (15 m): de 12 a 15 m o cartão encolhe até sumir (sem "pipoco"). Vento igual ao do capim (COLOR.r = altura, COLOR.g = fase).
// 29/10/2026 (T09) CÓPIA só para a grama curta do campão (o CapimCartao da Laje Nova não muda): o cartão vertical visto de cima virava
// "estrela"; agora cada tufo encolhe até sumir quando a câmera olha para ele de cima (|vista.y| de _VistaIni a _VistaFim) — o gramado
// embaixo (textura do chão) é o que aparece de cima, como num gramado de verdade.
Shader "PipaVerse/CapimCartao_GramaCurta"
{
    Properties
    {
        _Atlas ("Atlas da touceira (RGBA)", 2D) = "white" {}
        _Cutoff ("Corte do alpha", Range(0, 1)) = 0.42
        _Tinta ("Tinta", Color) = (1, 1, 1, 1)
        _Balanco ("Balanço no topo (m)", Float) = 0.04
        _VelBalanco ("Velocidade do balanço", Float) = 1.0
        _FimDist ("Some a partir de (m)", Float) = 15
        _Translucidez ("Translucidez", Range(0, 1)) = 0.35
        _VistaIni ("Começa a sumir (|vista.y|)", Range(0, 1)) = 0.62
        _VistaFim ("Sumiu (|vista.y|)", Range(0, 1)) = 0.86
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Atlas_ST; float4 _Tinta; float _Cutoff, _Balanco, _VelBalanco, _FimDist, _Translucidez, _VistaIni, _VistaFim;
        CBUFFER_END
        float4 _PV_VentoDir;
        TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);

        struct A { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 cor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

        float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

        float3 Cartao(A e, out float3 nw, out float3 basew)
        {
            float4x4 M = GetObjectToWorldMatrix();
            basew = float3(M._m03, M._m13, M._m23);
            float altura = length(float3(M._m01, M._m11, M._m21));
            float3 pc = TransformObjectToWorld(e.pos.xyz);
            float dist = length(basew - _WorldSpaceCameraPos);
            float f = saturate((_FimDist - dist) / 3.0);
            float vy = abs(normalize(basew + float3(0, 0.05, 0) - _WorldSpaceCameraPos).y);
            f *= saturate((_VistaFim - vy) / max(1e-3, _VistaFim - _VistaIni));
            pc = basew + (pc - basew) * f;
            nw = TransformObjectToWorldNormal(e.normal);
            float h = saturate(e.cor.r); float fase = e.cor.g * 6.2831853; float t = _Time.y * _VelBalanco;
            float2 dirv = _PV_VentoDir.xz; float forca = _PV_VentoDir.w;
            float rajada = 0.55 + 0.45 * sin(t * 0.85 - dot(basew.xz, dirv) * 0.18) + 0.2 * sin(t * 2.3 + basew.x * 0.31 + basew.z * 0.17);
            float k = h * h * _Balanco * altura * forca * f;
            float2 d = dirv * (0.35 + rajada) * k + float2(-dirv.y, dirv.x) * sin(t * 3.1 + fase + basew.z * 0.5) * k * 0.35;
            pc.xz += d;
            return pc;
        }
        ENDHLSL

        Pass
        {
            Name "CartaoForward"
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
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float2 uv : TEXCOORD2; float3 basew : TEXCOORD3; float fog : TEXCOORD4; float h : TEXCOORD5; };
            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e);
                float3 nw, bw; float3 pw = Cartao(e, nw, bw);
                s.ws = pw; s.nw = nw; s.basew = bw; s.uv = e.uv; s.h = e.cor.r;
                s.pos = TransformWorldToHClip(pw); s.fog = ComputeFogFactor(s.pos.z);
                return s;
            }
            half4 frag(V e, bool frente : SV_IsFrontFace) : SV_Target
            {
                float4 tx = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, e.uv);
                clip(tx.a - _Cutoff);
                float var = Hash21(e.basew.xz * 1.37), var2 = Hash21(e.basew.zx * 2.71 + 3.1);
                float3 alb = tx.rgb * _Tinta.rgb * (0.86 + 0.28 * var);
                alb *= lerp(float3(0.90, 1.04, 0.88), float3(1.10, 0.98, 0.82), var2);     // v11: tufo mais verde x mais seco
                // v11: normal do hemisfério da touceira (vem da malha, igual nas duas faces): a luz varia por cima/lado/sombra
                float3 n = normalize(normalize(e.nw) * 0.8 + float3(0, 0.2, 0));
                InputData d = (InputData)0;
                d.positionWS = e.ws; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(e.ws);
                d.shadowCoord = TransformWorldToShadowCoord(e.ws); d.fogCoord = e.fog; d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(e.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.alpha = 1; s.metallic = 0; s.occlusion = lerp(0.65, 1.0, saturate(e.h * 1.5)); s.normalTS = float3(0, 0, 1); s.smoothness = 0.2;
                half4 c = UniversalFragmentPBR(d, s);
                Light sol = GetMainLight(d.shadowCoord);
                c.rgb += alb * sol.color * sol.shadowAttenuation * pow(saturate(dot(-d.viewDirectionWS, sol.direction)), 4.0) * 0.6 * _Translucidez;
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
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); float3 nw, bw; s.pos = TransformWorldToHClip(Cartao(e, nw, bw)); s.uv = e.uv; return s; }
            half frag(V e) : SV_Target { clip(SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, e.uv).a - _Cutoff); return 0; }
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
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); float3 nw, bw; s.pos = TransformWorldToHClip(Cartao(e, nw, bw)); s.uv = e.uv; return s; }
            half4 frag(V e) : SV_Target { clip(SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, e.uv).a - _Cutoff); return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
