# t10: aplica no Assets/PipaVerse/Shaders/GramaLamina.shader as trocas mínimas (relê do disco, preserva fim de linha)
import sys
P = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Shaders/GramaLamina.shader"
raw = open(P, "rb").read().decode("utf-8"); crlf = "\r\n" in raw; s = raw.replace("\r\n", "\n")
if "ChaoNatural.hlsl" in s: print("já aplicado"); sys.exit(0)
trocas = [
 ('// do gramado. Some suave', '// do gramado. 12/11/2026 (t10): a cor do chão agora vem do mesmo ChaoNatural.hlsl do campão (grama com manchas, seco e gasto)\n// e a lâmina baixa onde o chão está gasto (terra aparecendo). Some suave'),
 ('''        _Translucidez ("Translucidez", Range(0, 1)) = 0.3
    }''', '''        _Translucidez ("Translucidez", Range(0, 1)) = 0.3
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
    }'''),
 ('''            float4 _Chao_ST; float4 _Tinta; float _MetrosPorRepeticao, _Base, _Ponta, _Balanco, _VelBalanco, _IniDist, _FimDist, _Translucidez;
        CBUFFER_END''', '''            float4 _Chao_ST; float4 _Tinta; float _MetrosPorRepeticao, _Base, _Ponta, _Balanco, _VelBalanco, _IniDist, _FimDist, _Translucidez;
            CHAO_NATURAL_PARAMS
        CBUFFER_END'''),
 ('''        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START''', '''        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "ChaoNaturalParams.hlsl"
        CBUFFER_START'''),
 ('''        TEXTURE2D(_Chao); SAMPLER(sampler_Chao);
''', '''        TEXTURE2D(_Chao); SAMPLER(sampler_Chao);
        #define CHAO_S(t, uv) SAMPLE_TEXTURE2D_LOD(t, sampler##t, uv, 2)
        #include "ChaoNatural.hlsl"
'''),
 ('''            f = f * f * (3 - 2 * f);
            pc.y''', '''            f = f * f * (3 - 2 * f);
            f *= 1 - 0.85 * ChaoGramaGasto(basew.xz, ChaoRuidos(basew.xz));   // t10: chão gasto = capim ralo e baixo
            pc.y'''),
 ('''                float2 uv = e.basew.xz / max(0.01, _MetrosPorRepeticao);
                float3 chao = SAMPLE_TEXTURE2D_LOD(_Chao, sampler_Chao, uv, 2).rgb;''', '''                half gasto; float3 chao = ChaoGramaCor(e.basew.xz, ChaoRuidos(e.basew.xz), gasto);   // t10: mesma cor do chão natural'''),
]
for a, b in trocas:
    assert s.count(a) == 1, "não achei: " + a[:60]
    s = s.replace(a, b)
if crlf: s = s.replace("\n", "\r\n")
open(P, "wb").write(s.encode("utf-8")); print("aplicado (crlf=%s)" % crlf)
