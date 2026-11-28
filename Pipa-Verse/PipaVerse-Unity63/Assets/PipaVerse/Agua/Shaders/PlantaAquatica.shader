// Plantas do fundo do lago (18/10/2026; fita-d'água e elódea aprovadas no Lago_Reelo.blend).
// - Balanço da água: cor do vértice R = altura ao longo da folha (0 base presa, 1 ponta solta), G = fase da folha.
//   A ponta oscila devagar em duas frequências (corrente + marola), a base não sai do lugar.
// - Cor como no Blender: nervuras ao longo da folha (listras em u) e ponta mais clara (v); dupla face com a normal virada atrás.
// - Luz: sol (com sombra recebida) + ambiente + um pouco de luz atravessando a folha (translucidez).
// Passes de profundidade com o MESMO balanço (a neblina da água lê a profundidade da cena).
Shader "PipaVerse/PlantaAquatica"
{
    Properties
    {
        _CorEscura ("Cor escura", Color) = (0.05, 0.13, 0.03, 1)
        _CorClara ("Cor clara", Color) = (0.17, 0.30, 0.07, 1)
        _CorPonta ("Cor da ponta", Color) = (0.30, 0.38, 0.10, 1)
        _Listras ("Listras por folha", Float) = 3
        _Balanco ("Balanço na ponta (m)", Float) = 0.07
        _VelBalanco ("Velocidade do balanço", Float) = 1.0
        _Translucidez ("Translucidez", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _CorEscura, _CorClara, _CorPonta;
            float _Listras, _Balanco, _VelBalanco, _Translucidez;
        CBUFFER_END

        float3 Balancar(float3 pw, float4 cor)
        {
            float h = cor.r; float fase = cor.g * 6.2831853;
            float t = _Time.y * _VelBalanco;
            float k = pow(saturate(h), 1.6) * _Balanco;
            float2 d = float2(sin(t * 0.9 + fase + pw.x * 0.35) + 0.35 * sin(t * 2.3 + fase * 1.7),
                              cos(t * 0.7 + fase * 1.3 + pw.z * 0.35) + 0.30 * sin(t * 1.9 + fase));
            pw.xz += d * k;
            pw.y -= dot(d, d) * k * 0.15;            // ao inclinar, a ponta desce um pouco (comprimento constante)
            return pw;
        }
        ENDHLSL

        Pass
        {
            Name "PlantaForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 posicaoOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 cor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 posicaoCS : SV_POSITION; float3 posicaoWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float neblina : TEXCOORD3; float4 cor : TEXCOORD4; };

            V vert(A e)
            {
                V s; UNITY_SETUP_INSTANCE_ID(e);
                float3 pw = Balancar(TransformObjectToWorld(e.posicaoOS.xyz), e.cor);
                s.posicaoWS = pw; s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posicaoCS = TransformWorldToHClip(pw); s.uv = e.uv; s.cor = e.cor;
                s.neblina = ComputeFogFactor(s.posicaoCS.z);
                return s;
            }

            half4 frag(V e, bool frente : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(e.normalWS) * (frente ? 1.0 : -1.0);
                float listra = 0.5 + 0.5 * sin(e.uv.x * _Listras * 6.2831853 + sin(e.uv.y * 9.0) * 1.5);
                float3 cor = lerp(_CorEscura.rgb, _CorClara.rgb, listra);
                cor = lerp(cor, _CorPonta.rgb, saturate(e.uv.y) * 0.6);
                cor *= 0.85 + 0.3 * frac(e.cor.g * 7.31);                      // cada folha num tom
                Light sol = GetMainLight(TransformWorldToShadowCoord(e.posicaoWS));
                float atenua = sol.shadowAttenuation;
                float ndl = saturate(dot(n, sol.direction));
                float atravessa = saturate(dot(-n, sol.direction)) * _Translucidez;
                float3 V_ = normalize(GetWorldSpaceViewDir(e.posicaoWS));
                float brilho = pow(saturate(dot(n, normalize(sol.direction + V_))), 40.0) * 0.15;
                float3 luz = SampleSH(n) + sol.color * atenua * (ndl + atravessa);
                float3 c = cor * luz + sol.color * atenua * brilho;
                c = MixFog(c, e.neblina);
                return half4(c, 1);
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
            struct A { float4 posicaoOS : POSITION; float4 cor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 posicaoCS : SV_POSITION; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); s.posicaoCS = TransformWorldToHClip(Balancar(TransformObjectToWorld(e.posicaoOS.xyz), e.cor)); return s; }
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
            struct A { float4 posicaoOS : POSITION; float3 normalOS : NORMAL; float4 cor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 posicaoCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V vert(A e) { V s; UNITY_SETUP_INSTANCE_ID(e); s.posicaoCS = TransformWorldToHClip(Balancar(TransformObjectToWorld(e.posicaoOS.xyz), e.cor)); s.normalWS = TransformObjectToWorldNormal(e.normalOS); return s; }
            half4 frag(V e) : SV_Target { return half4(normalize(e.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
