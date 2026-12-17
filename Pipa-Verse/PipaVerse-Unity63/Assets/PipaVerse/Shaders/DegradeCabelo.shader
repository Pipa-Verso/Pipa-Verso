// 11/12/2026 — Otávio (NPC 01): degradê do cabelo (barba rala nas laterais e na nuca), igual ao material Otavio_Degrade do Blender
// aprovado. No Blender: alpha = clamp( ColorRamp(Generated.Z; preto em _Ini, branco em _Fim) - Color Attribute ), cor base sólida,
// rugosidade 0,9. Aqui: Generated.Z (altura normalizada na caixa da malha) vem em uv2.x e o Color Attribute em uv2.y, gravados pelo
// montador (tools/ue/rs/otavio_montar.cs); a conta do alpha é a mesma, por pixel. Transparente (sem gravar profundidade).
Shader "PipaVerse/DegradeCabelo"
{
    Properties
    {
        _Cor ("Cor base", Color) = (0.2275, 0.1686, 0.1412, 1)
        _Ini ("Rampa: preto em", Range(0, 1)) = 0.05
        _Fim ("Rampa: branco em", Range(0, 1)) = 0.20
        _Suavidade ("Suavidade (1 - rugosidade)", Range(0, 1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Cor; float _Ini, _Fim, _Suavidade;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 normal : NORMAL; float2 uv2 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float Alfa(float2 g)
        {
            float rampa = saturate((g.x - _Ini) / max(1e-4, _Fim - _Ini));
            return saturate(rampa - g.y);
        }
        ENDHLSL

        Pass
        {
            Name "DegradeForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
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
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float2 g : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e);
                s.ws = TransformObjectToWorld(e.pos.xyz);
                s.nw = TransformObjectToWorldNormal(e.normal);
                s.g = e.uv2;
                s.pos = TransformWorldToHClip(s.ws);
                s.fog = ComputeFogFactor(s.pos.z);
                return s;
            }
            half4 frag(V e) : SV_Target
            {
                float a = Alfa(e.g);
                clip(a - 0.002);
                float3 n = normalize(e.nw);
                InputData d = (InputData)0;
                d.positionWS = e.ws; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(e.ws);
                d.shadowCoord = TransformWorldToShadowCoord(e.ws); d.fogCoord = e.fog; d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(e.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = _Cor.rgb; s.alpha = a; s.metallic = 0; s.occlusion = 1; s.normalTS = float3(0, 0, 1); s.smoothness = _Suavidade;
                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, e.fog);
                return half4(c.rgb, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
