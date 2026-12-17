# -*- coding: utf-8 -*-
# ITEM 11 — fase C (02/12): postes do modelo PosteGLB que ficaram a mais de 1,5 m da guia depois das fases A e B.
# A fase A só olhava até 6 m da guia. Aqui: se do poste até a guia é tudo calçada (chão de calçada/canteiro em todo o caminho, a
# cada 0,5 m) o poste está NO MEIO DA CALÇADA -> vai para a beira (0,8 m, braço para a rua) e TODO vão I11 dele é refeito (R) depois de
# conferido pela regra com a posição nova. Se no caminho há grama/praça/prédio (chão None), ele não está na calçada da rua: fica.
import os, sys, math, json
AQUI = os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(AQUI, "plano11b.py"), encoding="utf-8").read().split("# 1) Poste_043")[0])
d0 = json.load(open(os.path.join(AQUI, "plano11.json"), encoding="utf-8"))
FB = [l.rstrip("\n").split("|") for l in open(os.path.join(AQUI, "plano11b_unity.txt"), encoding="utf-8") if l.strip()]
for l in FB:
    if l[0] == "M": c = l[1]; T[c]["x"], T[c]["y"], T[c]["z"] = float(l[2]), float(l[3]), float(l[4])
    if l[0] == "V": VA.append((l[1], l[2]))
OUTROS[:] = [(cc, (T[cc]["x"] if cc in T else px), (T[cc]["z"] if cc in T else pz)) for cc, px, pz in OUTROS]; rebuild()
movidos = {m["caminho"] for m in d0["mover"]} | {l[1] for l in FB if l[0] == "M"}
cand = [c for c, a in d0["alvo"].items() if a.get("d_guia", 0) > 1.5 and c not in movidos]
out = []; plano = []; mexe = []
for c in sorted(cand):
    d = T[c]; q = Point(d["x"], d["z"]); pg = nearest_points(q, ASF_B)[1]; dg = q.distance(pg)
    n = max(2, int(dg / 0.5)); cal = all(chao(d["x"] + (pg.x - d["x"]) * k / n, d["z"] + (pg.y - d["z"]) * k / n) is not None for k in range(n - 1))
    if not cal:
        out.append(f"{c.split('/')[-1]}: {dg:.2f} m da guia, entre ele e a guia não é só calçada (praça/grama/canteiro) — fica"); continue
    p, rua, dt = beira(c, 12.0)
    if not p:
        out.append(f"{c.split('/')[-1]}: {dg:.2f} m da guia, NO MEIO DA CALÇADA, beira sem lugar livre em ±12 m"); continue
    mover(c, p, rua); mexe.append(c)
    out.append(f"{c.split('/')[-1]}: {dg:.2f} m da guia -> beira ({p[0]:.2f}, {p[1]:.2f}) corrido {dt} m")
# refazer os vãos dos movidos
for a, b in VA:
    if a in mexe or b in mexe:
        pa = P(a) if a in T else (REDE.get(a) or REDE_A.get(a)); pb = P(b) if b in T else (REDE.get(b) or REDE_A.get(b))
        m = vao(pa, pb, "ilha")
        out.append(f"   vão {a.split('/')[-1]}–{b.split('/')[-1]}: {m or 'ok'}")
        plano.append(f"R|{a}|{b}") if m is None else out.append("   PROBLEMA")
open(os.path.join(AQUI, "plano11c.txt"), "w", encoding="utf-8").write("ITEM 11 fase C\n" + "\n".join(out) + "\n")
open(os.path.join(AQUI, "plano11c_unity.txt"), "w", encoding="utf-8").write("\n".join(plano) + "\n")
print("\n".join(out))
