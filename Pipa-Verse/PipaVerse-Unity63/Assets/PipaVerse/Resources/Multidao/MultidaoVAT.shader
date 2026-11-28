// Multidão da Reelo City (08/10/2026, Eduardo #7: "no mínimo uns 5 mil npcs"). Pedestres desenhados por instância
// (Graphics.RenderMeshPrimitives): cada vértice pega a posição/normal do quadro da caminhada numa textura (VAT, gravada dos avatares
// Genies dos moradores — tools/multidao) e cada instância pega posição, guinada, quadro e escala de um buffer (_Inst).
// UM desenho por variante: as partes do avatar (pele, olhos, roupas, cabelo…) vêm no mesmo lote e cada vértice diz qual é a dele
// (uv1.y = parte); a cor de cada parte vem do material do avatar vivo, simplificada por modo (_Params[parte].x):
//   0 = tecido (URP/Lit: textura × cor), 1 = cor lisa (pele, olhos), 2 = cabelo/sobrancelha (máscara RGBA com 4 tintas, recorte).
Shader "PipaVerse/MultidaoVAT"
{
    Properties
    {
        _T0 ("T0", 2D) = "white" {} _T1 ("T1", 2D) = "white" {} _T2 ("T2", 2D) = "white" {} _T3 ("T3", 2D) = "white" {}
        _T4 ("T4", 2D) = "white" {} _T5 ("T5", 2D) = "white" {} _T6 ("T6", 2D) = "white" {} _T7 ("T7", 2D) = "white" {}
        _T8 ("T8", 2D) = "white" {} _T9 ("T9", 2D) = "white" {} _T10 ("T10", 2D) = "white" {} _T11 ("T11", 2D) = "white" {}
        _T12 ("T12", 2D) = "white" {} _T13 ("T13", 2D) = "white" {} _T14 ("T14", 2D) = "white" {} _T15 ("T15", 2D) = "white" {}
        _M0 ("M0", 2D) = "black" {} _M1 ("M1", 2D) = "black" {} _M2 ("M2", 2D) = "black" {} _M3 ("M3", 2D) = "black" {}
        _M4 ("M4", 2D) = "black" {} _M5 ("M5", 2D) = "black" {} _M6 ("M6", 2D) = "black" {} _M7 ("M7", 2D) = "black" {}
        _M8 ("M8", 2D) = "black" {} _M9 ("M9", 2D) = "black" {} _M10 ("M10", 2D) = "black" {} _M11 ("M11", 2D) = "black" {}
        _M12 ("M12", 2D) = "black" {} _M13 ("M13", 2D) = "black" {} _M14 ("M14", 2D) = "black" {} _M15 ("M15", 2D) = "black" {}
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    struct Inst { float4 posYaw; float4 quadroEscala; };   // (x, y, z, guinada rad) (quadro, escala, -, -)
    StructuredBuffer<Inst> _Inst;
    uint _Base;
    Texture2D<float4> _VatPos; Texture2D<float4> _VatNrm;
    float _Quadros;
    float4 _Cores[16]; float4 _CoresR[16]; float4 _CoresG[16]; float4 _CoresB[16]; float4 _Params[16];   // params: (modo, corte, -, -)

    TEXTURE2D(_T0); TEXTURE2D(_T1); TEXTURE2D(_T2); TEXTURE2D(_T3); TEXTURE2D(_T4); TEXTURE2D(_T5); TEXTURE2D(_T6); TEXTURE2D(_T7);
    TEXTURE2D(_T8); TEXTURE2D(_T9); TEXTURE2D(_T10); TEXTURE2D(_T11); TEXTURE2D(_T12); TEXTURE2D(_T13); TEXTURE2D(_T14); TEXTURE2D(_T15);
    TEXTURE2D(_M0); TEXTURE2D(_M1); TEXTURE2D(_M2); TEXTURE2D(_M3); TEXTURE2D(_M4); TEXTURE2D(_M5); TEXTURE2D(_M6); TEXTURE2D(_M7);
    TEXTURE2D(_M8); TEXTURE2D(_M9); TEXTURE2D(_M10); TEXTURE2D(_M11); TEXTURE2D(_M12); TEXTURE2D(_M13); TEXTURE2D(_M14); TEXTURE2D(_M15);
    // sampler_LinearRepeat já vem do Core da URP

    #define AMOSTRA(N) case N: t = SAMPLE_TEXTURE2D(_T##N, sampler_LinearRepeat, uv); m = SAMPLE_TEXTURE2D(_M##N, sampler_LinearRepeat, uv); break;

    struct Entrada { float3 pos : POSITION; float2 uv : TEXCOORD0; float2 id : TEXCOORD1; uint inst : SV_InstanceID; };

    void Animar(Entrada v, out float3 posW, out float3 nrmW)
    {
        Inst d = _Inst[_Base + v.inst];
        uint id = (uint)(v.id.x + 0.5);
        float q = d.quadroEscala.x; uint q0 = (uint)floor(q); uint q1 = (q0 + 1) % (uint)_Quadros; float w = q - q0;
        float3 p = lerp(_VatPos.Load(int3(id, q0, 0)).xyz, _VatPos.Load(int3(id, q1, 0)).xyz, w) * d.quadroEscala.y;
        float3 n = lerp(_VatNrm.Load(int3(id, q0, 0)).xyz, _VatNrm.Load(int3(id, q1, 0)).xyz, w);
        float s, c; sincos(d.posYaw.w, s, c);
        // guinada do jogo (Tri.Rot): frente = (-sen, 0, cos)
        float3x3 R = float3x3(c, 0, -s,  0, 1, 0,  s, 0, c);
        posW = mul(R, p) + d.posYaw.xyz;
        nrmW = normalize(mul(R, n));
    }

    half4 CorBase(float2 uv, uint parte)
    {
        half4 t = 1, m = 0;
        [branch] switch (parte)
        {
            AMOSTRA(0) AMOSTRA(1) AMOSTRA(2) AMOSTRA(3) AMOSTRA(4) AMOSTRA(5) AMOSTRA(6) AMOSTRA(7)
            AMOSTRA(8) AMOSTRA(9) AMOSTRA(10) AMOSTRA(11) AMOSTRA(12) AMOSTRA(13) AMOSTRA(14) AMOSTRA(15)
        }
        float4 pr = _Params[parte];
        half4 cor;
        if (pr.x < 0.5) cor = half4(t.rgb * _Cores[parte].rgb, 1);
        else if (pr.x < 1.5) cor = half4(_Cores[parte].rgb, 1);
        else
        {
            half3 c = _Cores[parte].rgb;
            c = lerp(c, _CoresR[parte].rgb, m.r); c = lerp(c, _CoresG[parte].rgb, m.g); c = lerp(c, _CoresB[parte].rgb, m.b);
            cor = half4(c * saturate(t.rgb * 1.6 + 0.25), t.a);
        }
        clip(cor.a - pr.y);
        return cor;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 posW : TEXCOORD1; float3 nrmW : TEXCOORD2; float fog : TEXCOORD3; nointerpolation uint parte : TEXCOORD4; };
            V2F vert(Entrada v)
            {
                V2F o; float3 pw, nw; Animar(v, pw, nw);
                o.posW = pw; o.nrmW = nw; o.uv = v.uv; o.pos = TransformWorldToHClip(pw); o.fog = ComputeFogFactor(o.pos.z); o.parte = (uint)(v.id.y + 0.5);
                return o;
            }
            half4 frag(V2F i, bool frente : SV_IsFrontFace) : SV_Target
            {
                half4 b = CorBase(i.uv, i.parte);
                float3 n = normalize(i.nrmW); if (!frente) n = -n;
                Light L = GetMainLight(TransformWorldToShadowCoord(i.posW));
                half3 luz = L.color * (saturate(dot(n, L.direction)) * L.shadowAttenuation * L.distanceAttenuation);
                half3 amb = SampleSH(n);
                half3 cor = b.rgb * (luz + amb);
                cor = MixFog(cor, i.fog);
                return half4(cor, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation uint parte : TEXCOORD1; };
            V2F vert(Entrada v)
            {
                V2F o; float3 pw, nw; Animar(v, pw, nw);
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
                o.pos = p; o.uv = v.uv; o.parte = (uint)(v.id.y + 0.5); return o;
            }
            half4 frag(V2F i) : SV_Target { CorBase(i.uv, i.parte); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation uint parte : TEXCOORD1; };
            V2F vert(Entrada v) { V2F o; float3 pw, nw; Animar(v, pw, nw); o.pos = TransformWorldToHClip(pw); o.uv = v.uv; o.parte = (uint)(v.id.y + 0.5); return o; }
            half4 frag(V2F i) : SV_Target { CorBase(i.uv, i.parte); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 nrmW : TEXCOORD1; nointerpolation uint parte : TEXCOORD2; };
            V2F vert(Entrada v) { V2F o; float3 pw, nw; Animar(v, pw, nw); o.pos = TransformWorldToHClip(pw); o.uv = v.uv; o.nrmW = nw; o.parte = (uint)(v.id.y + 0.5); return o; }
            half4 frag(V2F i) : SV_Target { CorBase(i.uv, i.parte); return half4(NormalizeNormalPerPixel(i.nrmW), 0); }
            ENDHLSL
        }
    }
}
