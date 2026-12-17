# 25/11/2026 (P04 SENTAR): lê medidas/lev_<tag>.csv (p04_sentar_levantar.cs) e mede o ARRASTO no sentar/levantar.
# Uso: python -I levantar.py <pasta medidas> <tag> [<tag2> ...]
# Por NPC e por trecho contínuo de fase (sentar, levantar, de_pe, sentado): quanto a RAIZ andou no plano (mm), quanto o QUADRIL andou (mm) e, para
# cada pé, o maior deslocamento no plano ENQUANTO ele está apoiado (osso a menos de 3 cm da altura mais baixa dele no trecho). Arrasto = pé apoiado
# andando mais de 30 mm com o corpo indo/voltando do assento.
import csv, io, os, sys, collections, math

APOIO, LIMITE = 0.03, 30.0
pasta = sys.argv[1]
for tag in sys.argv[2:]:
    f = os.path.join(pasta, "lev_" + tag + ".csv")
    if not os.path.exists(f):
        print(tag, "| sem arquivo lev_" + tag + ".csv")
        continue
    por = collections.defaultdict(list)
    for r in csv.DictReader(io.open(f, encoding="utf-8-sig"), delimiter=";"):
        por[r["nome"]].append(r)
    for nome, rs in por.items():
        trechos, i = [], 0
        while i < len(rs):
            j = i
            while j + 1 < len(rs) and rs[j + 1]["fase"] == rs[i]["fase"]:
                j += 1
            trechos.append((rs[i]["fase"], rs[i:j + 1]))
            i = j + 1
        for fase, t in trechos:
            if fase not in ("sentar", "levantar") or len(t) < 5:
                continue
            g = lambda r, k: float(r[k])
            raiz = max(math.hypot(g(r, "raiz_x") - g(t[0], "raiz_x"), g(r, "raiz_z") - g(t[0], "raiz_z")) for r in t) * 1000
            quad = math.hypot(g(t[-1], "quadril_x") - g(t[0], "quadril_x"), g(t[-1], "quadril_z") - g(t[0], "quadril_z")) * 1000
            pes = []
            for p in ("peE", "peD"):
                ymin = min(g(r, p + "_y") for r in t)
                ap = [r for r in t if g(r, p + "_y") <= ymin + APOIO]
                d = max(math.hypot(g(r, p + "_x") - g(ap[0], p + "_x"), g(r, p + "_z") - g(ap[0], p + "_z")) for r in ap) * 1000 if ap else float("nan")
                pes.append((d, len(ap)))
            dur = float(t[-1]["t"]) - float(t[0]["t"])
            pior = max(p[0] for p in pes)
            print(f"{tag} | {nome} | {fase} {dur:.2f} s ({len(t)} quadros) | raiz andou {raiz:.0f} mm | quadril foi {quad:.0f} mm | pé apoiado andou E {pes[0][0]:.0f} mm ({pes[0][1]} q) D {pes[1][0]:.0f} mm ({pes[1][1]} q) | {'ARRASTO' if pior > LIMITE or raiz > LIMITE else 'sem arrasto'}")
