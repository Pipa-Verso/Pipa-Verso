# -*- coding: utf-8 -*-
"""P04 (25/11 19:10, ordem do coordenador): Biomecânica (LIMITES e regra `fora` de tools/animacao/biomecanica.py, folga 0,5°) sobre os quadros do
jogador medidos no Play (medidas/tzj_<tag>.csv: clipe;t;pe;tz_*;joelho_*;quadril_*). A classe Biomecanica precisa do Blender (bpy); aqui os
LIMITES são lidos do próprio arquivo, sem importar bpy. Conversões: tornozelo da LEI (− = ponta para cima) = −tz do csv (+ = ponta para cima);
joelho_flex = joelho do csv (180 − ângulo coxa×canela); quadril_flex ≈ quadril do csv (180 − ângulo coluna×coxa).
Uso: python -I biomec_jogador.py <tag>  -> grava medidas/biomecanica_jogador.txt"""
import ast, csv, os, re, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); MED = os.path.join(AQUI, "..", "medidas")
src = open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read()
LIM = ast.literal_eval(re.search(r"LIMITES = (\{.*?\n\})", src, re.S).group(1))
tag = sys.argv[1] if len(sys.argv) > 1 else "final4b"
linhas = list(csv.DictReader(open(os.path.join(MED, f"tzj_{tag}.csv"), encoding="utf-8"), delimiter=";"))
fora = []; quadros = set(); juntas = 0
for r in linhas:
    quadros.add((r["clipe"], r["t"]))
    lado = "Left" if r["pe"] == "E" else "Right"
    for base, v in (("tornozelo", -float(r["tz_depois"])), ("joelho_flex", float(r["joelho_depois"])), ("quadril_flex", float(r["quadril_depois"]))):
        juntas += 1; lo, hi = LIM[base]
        if v < lo - 0.5 or v > hi + 0.5: fora.append((r["clipe"], r["t"], f"{lado}_{base}", round(v, 1), (lo, hi)))
por = {}
for c, t, j, v, l in fora: por.setdefault((c, j), []).append(v)
txt = [f"Biomecanica (LIMITES de tools/animacao/biomecanica.py, folga 0,5) — jogador, tzj_{tag}.csv",
       f"quadros: {len(quadros)} (clipes: {', '.join(sorted(set(c for c, _ in quadros)))}); medidas junta×quadro: {juntas}; fora: {len(fora)}"]
for (c, j), vs in sorted(por.items()): txt.append(f"  FORA {c} {j}: {len(vs)} quadros, {min(vs):+.1f}…{max(vs):+.1f}° (limite {LIM[j.split('_',1)[1]]})")
txt.append("NÃO MEDIDO (o csv não tem): quadril_abd/rot, joelho_rot (pé fora do plano da perna = inversão/eversão), joelho_hiperext, coluna, pescoço, ombro, cotovelo, punho")
open(os.path.join(MED, "biomecanica_jogador.txt"), "w", encoding="utf-8").write("\n".join(txt) + "\n"); print("\n".join(txt))
