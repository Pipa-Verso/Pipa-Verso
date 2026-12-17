# P01 24/11: velocidade antes (23/11) × final8 × V2 por obstáculo, skate e bike (m/s: chega → mín, altura, resultado, saída).
import re, os
M = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\medidas"
def ler(f):
    p = os.path.join(M, f + "_log.txt")
    if not os.path.exists(p): return None
    l = [x for x in open(p, encoding="utf-8", errors="replace") if x.startswith("RESUMO")]
    if not l: return None
    l = l[0]; g = lambda e: (re.search(e, l).group(1) if re.search(e, l) else "?")
    b, m, h, r, s = g(r"v na borda ([-\d,NaN]+)"), g(r"v mín\. sobre ([-\d,]+)"), g(r"altura máx ([-\d,]+) m"), g(r"\| (CRUZOU|VOLTOU|TRAVOU|CAIU|\?) v saída"), g(r"v saída ([-\d,NaN]+)")
    if b == "NaN": return f"sem medida de subida (obstáculo de bater/descer), alt {h} m, {r if r != '?' else 'sem resultado'}"
    return f"{b} → {m}, alt {h} m, {r}" + (f", sai {s}" if s not in ("NaN", "?") else "")
casos = [("funbox +x W10", "funbox_xp_W_10_video"), ("funbox −x W10", "funbox_xn_W_10_video"), ("funbox +x W+Shift", "funbox_xp_WS_14_lado"),
         ("funbox −x W+Shift", "funbox_xn_WS_14_lado"), ("funbox +x devagar (W0,5)", "funbox_xp_W_0p5_video"), ("quarter leste W10", "quarter_leste_xp_W_10_lado"),
         ("quarter leste W+Shift+Espaço", "quarter_leste_xp_WSP_14_lado"), ("quarter sul W4", "quarter_sul_zn_W_4_lado"), ("quarter sul W0,5", "quarter_sul_zn_W_0p5_lado"),
         ("bowl", None), ("ledge 1 W4", "ledge_1_zp_W_4_video"), ("ledge 2 W4", "ledge_2_xp_W_4_video"), ("corrimão W4", "corrimao_reto_zp_W_4_video"),
         ("plataforma/escada −x W8", "plataforma_degraus_xn_W_8_lado"), ("plataforma descendo W", "plataforma_degraus_xp_W_-2_lado")]
for veic in ("skate", "bike"):
    print(f"\n**{veic.upper()}**\n\n| obstáculo | ANTES (23/11) | final8 | V2 (24/11, com V3/V4 no skate) |\n|---|---|---|---|")
    for nome, c in casos:
        if c is None: c = "bowl_xp_vel_5_lado" if veic == "skate" else "bowl_xp_WSP_3_lado"
        cel = [ler(f"{p}_{veic}_{c}") or ("não medido nesta rodada" if p == "v2" else "não rodado") for p in ("antes", "final8", "v2")]
        print(f"| {nome} | " + " | ".join(cel) + " |")
