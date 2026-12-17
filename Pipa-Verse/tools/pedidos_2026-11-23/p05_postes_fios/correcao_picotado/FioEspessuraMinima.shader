// P05 POSTES_FIOS_PICOTADOS (26/11, preparado a seco; vai para Assets/PipaVerse/Shaders só na vaga)
// Causa: o fio é um tubo de 6 lados com raio de 7 mm (tools/energia/cidade/gerar_rede_blender.py:278; telefone :282,
// ramal :305). Com 1080 linhas e FOV 60°, 1 px mede 1,3 cm a 12 m e 3,2 cm a 30 m: o fio fica com 0,44 px a 30 m,
// a rasterização acerta só alguns pixels e o cabo vira traços soltos no céu.
// Correção: no vértice, empurra a superfície pela normal até o fio ter pelo menos _PxMin (= 1) pixel de diâmetro na tela.
// 26/11 04:45: HIPÓTESE (não provada) do fio igual ligado × desligado na vaga de 04:28: P._m11 < 0 (projeção invertida em Y ao desenhar em
// textura intermediária) → pixel negativo → acréscimo zero. Daí o abs(). PROVA na próxima vaga: global _FioDebug = 1 pinta o fio:
// VERMELHO = 1 se P._m11 < 0 (sinal cru), VERDE = 1 se houve acréscimo (extra > 0), azul = 1 − verde.
// CHAVE: global _FioDesligado (Shader.SetGlobalFloat) — 0 (padrão, nunca setado) = ligado; 1 = malha no tamanho real (como antes).
// Perto (fio maior que _PxMin px) nada muda. Custo: ~10 operações por vértice, sem textura, sem passe extra.
// Para não ficar "grosso" de longe, a cor clareia em direção ao céu na mesma proporção (cobertura < 1 px => mistura).
Shader "PipaVerse/FioEspessuraMinima"
{
    Properties
    {
        _BaseColor ("Cor do fio", Color) = (0.06, 0.06, 0.06, 1)
        _Raio ("Raio real da malha (m)", Float) = 0.007
        _PxMin ("Diâmetro mínimo na tela (px)", Float) = 1.0
        _Brilho ("Brilho especular", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Raio; float _PxMin; half _Brilho;
            CBUFFER_END
            float _FioDesligado;   // global: chave ligado × desligado no mesmo Play
            float _FioDebug;       // global: 1 = pinta o fio com o diagnóstico (sinal de _m11 e acréscimo)

            struct A { float4 pos : POSITION; float3 nrm : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; half cob : TEXCOORD2; half fog : TEXCOORD3; half2 dbg : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 n = TransformObjectToWorldNormal(i.nrm);
                float dist = max(distance(ws, GetCameraPositionWS()), 0.01);
                // tamanho de 1 pixel em metros nessa distância (projeção perspectiva: 2·d / (P11 · altura))
                float px = 2.0 * dist / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                float raioMin = max(0.5 * _PxMin * px * (1.0 - _FioDesligado), _Raio);
                float extra = max(raioMin - _Raio, 0.0);
                o.dbg = half2(UNITY_MATRIX_P._m11 < 0 ? 1 : 0, extra > 0 ? 1 : 0);
                ws += n * extra;                                   // engrossa só quando ficaria abaixo de _PxMin
                o.cob = (half)saturate(_Raio / max(raioMin, 1e-5)); // 1 = tamanho real; < 1 = engrossado
                o.ws = ws; o.n = n; o.cs = TransformWorldToHClip(ws);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                if (_FioDebug > 0.5) return half4(i.dbg.x, i.dbg.y, 1 - i.dbg.y, 1);
                Light l = GetMainLight();
                half3 n = normalize(i.n);
                half3 vdir = normalize(GetCameraPositionWS() - i.ws);
                half dif = saturate(dot(n, l.direction)) * 0.8h + 0.2h;
                half esp = pow(saturate(dot(reflect(-l.direction, n), vdir)), 24.0h) * _Brilho;
                half3 c = _BaseColor.rgb * (dif * l.color + SampleSH(n)) + esp * l.color;
                // fio engrossado: mistura com o ambiente na proporção da cobertura real, mantendo-o contínuo e fino ao olho
                c = lerp(SampleSH(half3(0, 1, 0)) * 0.9h, c, lerp(0.55h, 1.0h, i.cob));
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex VertD
            #pragma fragment FragD
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Raio; float _PxMin; half _Brilho;
            CBUFFER_END
            float _FioDesligado;
            struct A { float4 pos : POSITION; float3 nrm : NORMAL; };
            float4 VertD(A i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.pos.xyz); float3 n = TransformObjectToWorldNormal(i.nrm);
                float dist = max(distance(ws, GetCameraPositionWS()), 0.01);
                float px = 2.0 * dist / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                ws += n * max(0.5 * _PxMin * px * (1.0 - _FioDesligado) - _Raio, 0.0);
                return TransformWorldToHClip(ws);
            }
            half FragD() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertS
            #pragma fragment FragS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Raio; float _PxMin; half _Brilho;
            CBUFFER_END
            float3 _LightDirection;
            struct A { float4 pos : POSITION; float3 nrm : NORMAL; };
            float4 VertS(A i) : SV_POSITION
            {   // sombra no tamanho REAL da malha (como hoje): engrossar só vale para o que a câmera vê
                float3 ws = TransformObjectToWorld(i.pos.xyz); float3 n = TransformObjectToWorldNormal(i.nrm);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 FragS() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
