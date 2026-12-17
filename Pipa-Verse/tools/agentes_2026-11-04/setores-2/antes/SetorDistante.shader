// 04/11/2026 (plano de otimização, etapa 3): cidade distante (HLOD com textura). Cada célula da cidade é uma malha só,
// simplificada, pintada por UM atlas da cidade (WebSetores.cs): cada material virou um ladrilho do atlas; o vértice guarda a UV
// original (que repete) em UV0 e o ladrilho em UV1 (xy = canto, z = tamanho, w = 1 se tem recorte de alfa). Aqui a UV repete
// dentro do ladrilho (frac) com o mip calculado da UV contínua (sem costura); quando o ladrilho fica pequeno demais para a borda
// dele (_MaxLod), passa suavemente para a cor média do ladrilho (cor do vértice) — de longe nada cintila e nada fica liso.
// Folhagem (recorte) vira pontilhado estável de longe. Luz: sol + ambiente + névoa, sem sombra; 1 desenho por célula.
Shader "PipaVerse/SetorDistante"
{
    Properties
    {
        _Atlas ("Atlas", 2D) = "white" {}
        _AtlasTam ("Tamanho do atlas (px)", Float) = 4096
        _MaxLod ("Mip máximo dentro do ladrilho", Float) = 3
        _Brilho ("Brilho", Range(0.5, 1.5)) = 1.0
    }
    HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
        CBUFFER_START(UnityPerMaterial)
            float4 _Atlas_ST;
            float _AtlasTam, _MaxLod;
            half _Brilho;
        CBUFFER_END

        // cor do atlas no ladrilho: rgb = albedo, a = cobertura
        half4 CorAtlas(float2 uv, float4 ret, half4 media, float2 posTela)
        {
            float2 dx = ddx(uv) * ret.z * _AtlasTam, dy = ddy(uv) * ret.z * _AtlasTam;
            float lod = 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8));
            float2 a = ret.xy + frac(uv) * ret.z;
            half4 t = SAMPLE_TEXTURE2D_LOD(_Atlas, sampler_Atlas, a, clamp(lod, 0, _MaxLod));
            half k = saturate(lod - _MaxLod);
            half4 c;
            c.rgb = lerp(t.rgb, media.rgb, k);
            if (ret.w > 0.5)
            {
                // recorte: de perto o alfa da textura; de longe, a cobertura média em pontilhado (ruído fixo na tela)
                half ruido = frac(52.9829189 * frac(dot(posTela, float2(0.06711056, 0.00583715))));
                half limite = lerp(0.5, ruido, k);
                c.a = lerp(t.a, media.a, k) - limite;
            }
            else c.a = 1;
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
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 ret : TEXCOORD1; half4 media : TEXCOORD2; half3 luz : TEXCOORD3; half fog : TEXCOORD4; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                half3 n = TransformObjectToWorldNormal(i.normalOS);
                Light sol = GetMainLight();
                o.luz = (sol.color * saturate(dot(n, sol.direction)) + SampleSH(n)) * _Brilho;
                o.positionCS = p.positionCS;
                o.uv = i.uv0; o.ret = i.uv1; o.media = i.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 c = CorAtlas(i.uv, i.ret, i.media, i.positionCS.xy);
                clip(c.a);
                return half4(MixFog(c.rgb * i.luz, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 ret : TEXCOORD1; half4 media : TEXCOORD2; };
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = i.uv0; o.ret = i.uv1; o.media = i.color; return o; }
            half frag(Varyings i) : SV_Target { if (i.ret.w > 0.5) clip(CorAtlas(i.uv, i.ret, i.media, i.positionCS.xy).a); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; float2 uv : TEXCOORD1; float4 ret : TEXCOORD2; half4 media : TEXCOORD3; };
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv0; o.ret = i.uv1; o.media = i.color; return o; }
            half4 frag(Varyings i) : SV_Target { if (i.ret.w > 0.5) clip(CorAtlas(i.uv, i.ret, i.media, i.positionCS.xy).a); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
