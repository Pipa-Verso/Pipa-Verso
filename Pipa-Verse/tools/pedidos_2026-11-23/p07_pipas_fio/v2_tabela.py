# P07_PELE_V2: tabela da pele e da roupa (todos os quadros medidos), por rodada k (4 = sem mudança, 5 = com aplicar8b),
# + regressão "mesma pipa volta" (até 120 s) + fotos de zoom. Imprime "PELE PASSOU" / "PELE NÃO PASSOU" da rodada.
# Uso: python v2_tabela.py <pasta medidas> <k>
import sys, re, os, glob, statistics
M = sys.argv[1]; k = sys.argv[2] if len(sys.argv) > 2 else "4"; ok = True
EV = os.path.normpath(os.path.join(M, "..", "..", "..", "..", "production", "qa", "evidence", "pedidos_2026-11-23", "p07_pipas_fio"))
RX = r"\n  ([0-9,]+)s clipe=(\S*) peso_pose=([0-9,]+) .*?ombro_abd_Left=(-?\d+).*?VOLTAS sem costura: (\d+)/\d+ vértices dentro, prof ([0-9,]+)mm \([^)]*\) \| PELE voltas: (\d+) dentro, prof ([0-9,]+)mm"
print(f"### rodada {k} ({'sem mudança' if k == '4' else 'com aplicar8b: braço esq. +5° no clipe de empinar'})")
print("| Criança | Estado | Quadros | clipes | abd ombro esq. (mín–máx) | PELE: quadros dentro | PELE: máx. | ROUPA: quadros dentro | ROUPA: máx. |")
print("|---|---|---|---|---|---|---|---|---|")
for n in ("Vitor", "Manu"):
    for est, rots, minimo in (("clipe puro (pose calculada desligada)", [f"CRU{k}_" + n], 150), ("só empinando", [f"BASE{k}_" + n], 1), ("puxando do fio", [f"PUX{k}_" + n, f"PUX{k}b_" + n], 150 if k == "4" else 1)):
        L = []
        for rot in rots:
            f = os.path.join(M, rot + "_resumo.txt")
            if os.path.exists(f): L += re.findall(RX, open(f, encoding="utf-8").read())
        if not L:
            print(f"| {n} | {est} | 0 | — | — | — | — | — | — |")
            if minimo > 1: ok = False
            continue
        clipes = sorted(set(x[1] for x in L)); abd = [int(x[3]) for x in L]
        pd = sum(1 for x in L if int(x[6]) > 0); rd = sum(1 for x in L if int(x[4]) > 0)
        print(f"| {n} | {est} | {len(L)} | {','.join(clipes)} | {min(abd)}–{max(abd)}° | {pd} | {max(float(x[7].replace(',', '.')) for x in L):.1f} mm | {rd} | {max(float(x[5].replace(',', '.')) for x in L):.1f} mm |")
        if pd: ok = False
        if len(L) < minimo: print(f"  {n}: só {len(L)} quadros em '{est}' (< {minimo})"); ok = False
print("-- regressão (a MESMA pipa_id volta ao ar, até 120 s depois do enrosco, também quando a criança deixa cair e vai buscar):")
for n in ("Vitor", "Manu"):
    t = "".join(open(f, encoding="utf-8").read() for f in sorted(glob.glob(os.path.join(M, f"PUX{k}*_{n}_resumo.txt"))))
    enr = re.findall(r"([0-9,]+)s ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t); volta = re.findall(r"([0-9,]+)s VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+)", t)
    fim = re.findall(r"presas agora (\d+)", t); mesma = [(e[2], float(v[0].replace(',', '.')) - float(e[0].replace(',', '.'))) for v in volta for e in enr if v[2] == e[2]]
    print(f"  {n}: enroscos {[(e[1], e[2]) for e in enr]} | voltou {[(v[1], v[2]) for v in volta]} | MESMA pipa: {'SIM ' + str([f'{a} em {b:.0f} s' for a, b in mesma]) if mesma else 'NÃO'} | presas no fim: {fim}")
f = os.path.join(M, f"v2_regressao_fio_{k}.txt")
if os.path.exists(f): print("  gancho × fio visível:", open(f, encoding="utf-8").read().strip().splitlines()[-1])
print("fotos de zoom:", sorted(os.path.basename(x) for x in glob.glob(os.path.join(EV, f"*{k}_*zoom_*.png"))))
print("PELE PASSOU" if ok else "PELE NÃO PASSOU")
