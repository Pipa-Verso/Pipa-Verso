// 04/11/2026 (plano de otimização, etapa 3): cidade distante (HLOD com textura). Cada célula da cidade é uma malha só pintada
// por UM atlas da cidade (WebSetores.cs): cada material virou um ladrilho do atlas. UV0 = UV original (repete), UV1 = ladrilho
// (xy = canto, z = tamanho útil, w = 0 opaco ou 1 + corte do alfa), UV2 = ponto de referência do objeto (xyz, no espaço da
// célula) e w = distância de corte dele com lodBias/tan(fov/2) = 1. Cor do vértice = cor média (linear) do ladrilho.
// v6 (agente C2, 04/11 noite): (1) cada objeto some na MESMA distância em que o LODGroup dele (ou o CortePorTamanho) o cortaria
// — antes a versão distante desenhava até o horizonte o que o original já não mostrava (os "pontinhos ao longe"); (2) a cor
// média (linear, meia precisão) vem do vértice; (3) recorte igual ao Lit (alfa do mip contra o corte do material), sem pontilhado;
// (4) névoa por pixel (o chão tem triângulos de 100 m: por vértice a névoa clareava o piso); (5) duas faces quando o material
// original é de duas faces (Triplanar, glTF doubleSided), com a luz do verso. Luz: sol + ambiente, sem sombra (as células só
// aparecem além de 110 m e a sombra do URP vai até 90 m); a diferença do Lit (metálico, oclusão, desgaste) já vem calibrada
// no ladrilho (WebSetores.Calibrar).
// agente X (05/11/2026): reflexo do céu como o Lit (GlossyEnvironmentReflection × EnvironmentBRDFSpecular dielétrico). Sem ele, na
// troca a versão distante ficava mais escura e menos azulada que o original (medido em Play a 120 m: 59,39,41 × 66,53,57) — é uma
// SOMA (reflexo), que a calibração multiplicativa não alcança em textura escura. A rugosidade vem no alfa da cor do vértice
// (material opaco; no recorte o alfa é a cobertura e a rugosidade fica 0,8).
Shader "PipaVerse/SetorDistante"
{
    Properties
    {
        _Atlas ("Atlas", 2D) = "white" {}
        _AtlasTam ("Tamanho do atlas (px)", Float) = 4096
        _MaxLod ("Mip máximo dentro do ladrilho (relativo ao ladrilho)", Float) = 3
        _Brilho ("Brilho", Range(0.5, 1.5)) = 1.0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces", Float) = 2
    }
    HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
        CBUFFER_START(UnityPerMaterial)
            float4 _Atlas_ST;
            float _AtlasTam, _MaxLod, _Cull;
            half _Brilho;
        CBUFFER_END
        // lodBias / tan(fov/2) da câmera do jogo (StreamingSetores); 0 = ainda não definido (usa o padrão: FOV 60, lodBias 1)
        float _SetorLodK;

        // o objeto (ponto de referência do LODGroup dele) já estaria cortado pelo original nesta distância?
        bool Cortado(float4 ref)
        {
            float k = _SetorLodK > 0 ? _SetorLodK : 1.7320508;
            float3 p = TransformObjectToWorld(ref.xyz);
            return distance(p, _WorldSpaceCameraPos) > ref.w * k;
        }

        // cor do atlas no ladrilho: rgb = albedo, a = cobertura (já menos o corte quando o material tem recorte)
        half4 CorAtlas(float2 uv, float4 ret, half4 media)
        {
            float tam = ret.z * _AtlasTam;                       // px úteis do ladrilho
            float2 dx = ddx(uv) * tam, dy = ddy(uv) * tam;
            float lod = 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8));
            float2 a = ret.xy + frac(uv) * ret.z;
            // ladrilho inteiro T = útil × 16/14 px, borda T/16: o mip pode subir até log2(T/16) sem pegar o vizinho
            float mipTodo = log2(tam * (16.0 / 14.0));
            float maxLod = max(0.0, mipTodo - 4.0);
            half4 t = SAMPLE_TEXTURE2D_LOD(_Atlas, sampler_Atlas, a, clamp(lod, 0, maxLod));
            // cor média: a do vértice (exata). O mip do atlas comprimido NÃO serve: um bloco BC 4×4 cobre vários ladrilhos de 32 px
            // e mistura as cores (medido 04/11: parede laranja 184,55,30 virava 88,62,35)
            half k = saturate(lod - maxLod);
            half4 c;
            c.rgb = lerp(t.rgb, media.rgb, k);
            c.a = ret.w > 0.5 ? lerp(t.a, media.a, k) - (ret.w - 1.0) : 1;
            return c;
        }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 ret : TEXCOORD1; half4 media : TEXCOORD2; half3 luz : TEXCOORD3; half3 luzVerso : TEXCOORD4; float fogZ : TEXCOORD5; float3 posWS : TEXCOORD6; half3 nWS : TEXCOORD7; };
            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                if (Cortado(i.uv2)) { o.positionCS = float4(-2, -2, -2, 1); return o; }   // fora da tela: triângulo descartado
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                half3 n = TransformObjectToWorldNormal(i.normalOS);
                Light sol = GetMainLight();
                o.luz = (sol.color * saturate(dot(n, sol.direction)) + SampleSH(n)) * _Brilho;
                o.luzVerso = (sol.color * saturate(dot(-n, sol.direction)) + SampleSH(-n)) * _Brilho;
                o.positionCS = p.positionCS;
                o.uv = i.uv0; o.ret = i.uv1; o.media = i.color;
                o.fogZ = p.positionCS.z;
                o.posWS = p.positionWS; o.nWS = n;
                return o;
            }
            half4 frag(Varyings i, bool frente : SV_IsFrontFace) : SV_Target
            {
                half4 c = CorAtlas(i.uv, i.ret, i.media);
                clip(c.a);
                half3 luz = frente ? i.luz : i.luzVerso;
                // reflexo do céu (Lit dielétrico: especular 0,04, surfaceReduction e o termo de Fresnel do URP)
                half3 n = normalize(i.nWS) * (frente ? 1.0h : -1.0h);
                half3 v = GetWorldSpaceNormalizeViewDir(i.posWS);
                half nv = saturate(dot(n, v));
                half rugP = i.ret.w > 0.5 ? 0.8h : i.media.a;
                half rug = max(rugP * rugP, 0.0078125h);
                half rasante = saturate(1.0h - rugP + 0.04h);
                half f = (1.0h - nv); f = f * f * f * f;
                half3 ceu = GlossyEnvironmentReflection(reflect(-v, n), rugP, 1.0h) * (lerp(0.04h, rasante, f) / (rug * rug + 1.0h));
                return half4(MixFog(c.rgb * luz * 0.96h + ceu * _Brilho, ComputeFogFactor(i.fogZ)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 ret : TEXCOORD1; half4 media : TEXCOORD2; };
            Varyings vert(Attributes i) { Varyings o = (Varyings)0; if (Cortado(i.uv2)) { o.positionCS = float4(-2, -2, -2, 1); return o; } o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = i.uv0; o.ret = i.uv1; o.media = i.color; return o; }
            half frag(Varyings i) : SV_Target { if (i.ret.w > 0.5) clip(CorAtlas(i.uv, i.ret, i.media).a); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; float2 uv : TEXCOORD1; float4 ret : TEXCOORD2; half4 media : TEXCOORD3; };
            Varyings vert(Attributes i) { Varyings o = (Varyings)0; if (Cortado(i.uv2)) { o.positionCS = float4(-2, -2, -2, 1); return o; } o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv0; o.ret = i.uv1; o.media = i.color; return o; }
            half4 frag(Varyings i, bool frente : SV_IsFrontFace) : SV_Target { if (i.ret.w > 0.5) clip(CorAtlas(i.uv, i.ret, i.media).a); half3 n = NormalizeNormalPerPixel(i.n); return half4(frente ? n : -n, 0); }
            ENDHLSL
        }
    }
}
