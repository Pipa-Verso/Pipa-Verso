// 12/11/2026 (t10, Eduardo: "Esse campo a grama tá estranha, não parece grama, e a terra não parece terra.")
// Chão natural em coordenadas do MUNDO (metros, projeção de cima): grama de campo e terra batida com fotos PBR do ambientCG (CC0),
// sem repetição visível: (1) cada foto é lida em 2 escalas com giro e misturada por um ruído; (2) ruído macro de ~75 m e meso de
// ~19 m dá manchas de grama mais escura/mais clara, partes secas amareladas e partes gastas (terra aparecendo, borda guiada pela
// própria foto); (3) na terra, manchas de capim invadindo. Usado pelo chão (PipaVerse/ChaoNatural) e pela grama 3D do campão
// (PipaVerse/GramaLamina), que tira daqui a cor do chão embaixo de cada lâmina e baixa a lâmina onde o chão está gasto.
#ifndef PV_CHAO_NATURAL_INCLUDED
#define PV_CHAO_NATURAL_INCLUDED

// os parâmetros (CHAO_NATURAL_PARAMS) ficam em ChaoNaturalParams.hlsl, declarados no CBUFFER de quem inclui ANTES deste arquivo

TEXTURE2D(_GramaA);  SAMPLER(sampler_GramaA);
TEXTURE2D(_GramaA_N); SAMPLER(sampler_GramaA_N);
TEXTURE2D(_GramaB);  SAMPLER(sampler_GramaB);
TEXTURE2D(_Trans);   SAMPLER(sampler_Trans);
TEXTURE2D(_Trans_N); SAMPLER(sampler_Trans_N);
TEXTURE2D(_Terra);   SAMPLER(sampler_Terra);
TEXTURE2D(_Terra_N); SAMPLER(sampler_Terra_N);
TEXTURE2D(_Ruido);   SAMPLER(sampler_Ruido);

// quem inclui pode trocar a leitura (a grama 3D lê com LOD fixo, inclusive no vértice)
#ifndef CHAO_S
#define CHAO_S(t, uv) SAMPLE_TEXTURE2D(t, sampler##t, uv)
#endif

float2 ChaoRot(float2 p, float a) { float s, c; sincos(a, s, c); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }
half ChaoLum(half3 c) { return dot(c, half3(0.3, 0.59, 0.11)); }

struct ChaoRuido { half4 r1; half4 r2; };
ChaoRuido ChaoRuidos(float2 p)
{
    ChaoRuido o;
    o.r1 = CHAO_S(_Ruido, p / _MacroM);
    o.r2 = CHAO_S(_Ruido, ChaoRot(p, 0.61) / _MesoM + 0.37);
    return o;
}

// 0..1: onde o gramado está gasto (só o ruído; a borda fina vem da foto da transição)
half ChaoGastoBase(ChaoRuido n) { return n.r1.b * 0.6 + n.r2.a * 0.4; }

// grama de campo: cor + quanto está gasto (0 = grama cheia, 1 = terra com capim ralo)
half3 ChaoGramaCor(float2 p, ChaoRuido n, out half gasto)
{
    half3 a1 = CHAO_S(_GramaA, p / _GramaM).rgb;
    half3 a2 = CHAO_S(_GramaA, ChaoRot(p, 1.13) / (_GramaM * 2.7) + 0.5).rgb;
    half3 g = lerp(a1, a2, saturate((n.r2.a - 0.3) * 1.6) * 0.6) * _TintaA.rgb;
    half3 b = CHAO_S(_GramaB, ChaoRot(p, 2.3) / (_GramaM * 1.2)).rgb * _TintaB.rgb;
    half mB = smoothstep(0.36, 0.64, n.r1.g * 0.55 + n.r2.r * 0.45);
    g = lerp(g, b, mB * _MisturaB);
    half seco = smoothstep(_SecoLimiar, _SecoLimiar + 0.25, n.r1.r * 0.6 + n.r2.g * 0.4) * _SecoForca;
    g *= lerp(half3(1, 1, 1), half3(1.16, 1.03, 0.62), seco);
    g *= lerp(1 - _VarBrilho, 1 + _VarBrilho, n.r2.b * 0.5 + n.r1.a * 0.5);
    half3 tr = CHAO_S(_Trans, p / _TransM).rgb * _TintaTrans.rgb;
    half m = ChaoGastoBase(n) + (ChaoLum(tr) - 0.15) * 0.5;
    gasto = smoothstep(_GastoLimiar - 0.08, _GastoLimiar + 0.08, m) * _GastoForca;
    return lerp(g, tr, gasto);
}

// só o "gasto" (sem a cor) — a grama 3D usa no vértice para baixar as lâminas onde o chão está gasto
half ChaoGramaGasto(float2 p, ChaoRuido n)
{
    half3 tr = CHAO_S(_Trans, p / _TransM).rgb * _TintaTrans.rgb;
    return smoothstep(_GastoLimiar - 0.08, _GastoLimiar + 0.08, ChaoGastoBase(n) + (ChaoLum(tr) - 0.15) * 0.5) * _GastoForca;
}

// terra batida: cor + quanto o capim invadiu
half3 ChaoTerraCor(float2 p, ChaoRuido n, out half inv)
{
    half3 t1 = CHAO_S(_Terra, p / _TerraM).rgb;
    half3 t2 = CHAO_S(_Terra, ChaoRot(p, 0.87) / (_TerraM * 3.1) + 0.21).rgb;
    half3 t = lerp(t1, t2, saturate((n.r2.a - 0.3) * 1.6) * 0.5);
    t *= lerp(_TerraEscura.rgb, _TerraClara.rgb, saturate(n.r1.r * 0.6 + n.r2.g * 0.4));
    half3 tr = CHAO_S(_Trans, p / _TransM + 0.43).rgb * _TintaTrans.rgb;
    half m = n.r1.b * 0.6 + n.r2.b * 0.4 + (ChaoLum(tr) - 0.15) * 0.5;
    inv = smoothstep(_InvasaoLimiar - 0.08, _InvasaoLimiar + 0.08, m);
    return lerp(t, tr, inv);
}

#endif
