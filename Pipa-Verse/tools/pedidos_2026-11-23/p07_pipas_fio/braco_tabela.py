# P04_PELE_BRACO: tabela por criança (corpo) × modo — pele braço×tronco em TODOS os quadros medidos, juntas fora da Biomecanica
# (os limites de tools/animacao/biomecanica.py, porta no p07_medir.Junta), mão×carretel, abd do ombro esquerdo; + regressão do
# pedido 7 (mesma pipa_id de volta, 0 presas) + a foto do pedido 7 (enquadramento conferido). Imprime "BRACO PASSOU"/"NÃO PASSOU".
# Uso: python braco_tabela.py <pasta medidas>
import sys, re, os, glob
M = sys.argv[1]; ok = True
RX = r"\n  ([0-9,]+)s clipe=(\S*) peso_pose=([0-9,]+)(.*?)\| braço_dentro_tronco=.*?mão_dentro_carretel=([0-9,]+)mm.*?PELE voltas: (\d+) dentro, prof ([0-9,]+)mm"
f2 = lambda x: float(x.replace(",", "."))
print("| Criança | Corpo | Modo | Quadros | PELE: quadros dentro | PELE máx. | juntas FORA (quadros) | abd ombro esq. | mão×carretel máx. |")
print("|---|---|---|---|---|---|---|---|---|")
ARQS = sorted(f for p in ("CRU8_", "BASE8_", "PUX8_", "FOTO8_", "CRU8P_") for f in glob.glob(os.path.join(M, p + "*_resumo.txt")))
for f in ARQS:
    rot = os.path.basename(f)[:-len("_resumo.txt")]; modo, nome = rot.split("_", 1); modo = "CRU+pegada" if modo == "CRU8P" else modo[:-1]
    t = open(f, encoding="utf-8").read()
    corpo = re.search(r"CORPO [^:]*: ([^\n]*)", t); corpo = corpo.group(1) if corpo else "?"
    L = re.findall(RX, t)
    if not L: print(f"| {nome} | {corpo} | {modo} | 0 | — | — | — | — | — |"); ok = False; continue
    pd = sum(1 for x in L if int(x[5]) > 0); fora = sum(1 for x in L if "(FORA)" in x[3])
    abd = [int(m) for x in L for m in re.findall(r"ombro_abd_Left=(-?\d+)", x[3])]
    print(f"| {nome} | {corpo} | {modo} | {len(L)} | {pd} | {max(f2(x[6]) for x in L):.1f} mm | {fora} | {min(abd) if abd else '—'}–{max(abd) if abd else '—'}° | {max(f2(x[4]) for x in L):.1f} mm |")
    if pd or fora: ok = False
    if modo in ("CRU", "BASE") and len(L) < 100: print(f"  {nome} {modo}: só {len(L)} quadros (< 100)"); ok = False
    if modo == "PUX" and len(L) < 60: print(f"  {nome} PUX: só {len(L)} quadros puxando (< 60)"); ok = False
fa = os.path.join(M, "BASE8A_Vitor_resumo.txt")
if os.path.exists(fa):
    L = re.findall(RX, open(fa, encoding="utf-8").read()); abd = [int(m) for x in L for m in re.findall(r"ombro_abd_Left=(-?\d+)", x[3])]
    print(f"| Vitor | (ANTES: clipes/pose originais, só para comparar) | BASE | {len(L)} | {sum(1 for x in L if int(x[5]) > 0)} | {max([f2(x[6]) for x in L], default=0):.1f} mm | {sum(1 for x in L if '(FORA)' in x[3])} | {min(abd) if abd else '—'}–{max(abd) if abd else '—'}° | — |")
EV = os.path.normpath(os.path.join(M, "..", "..", "..", "..", "production", "qa", "evidence", "pedidos_2026-11-23", "p07_pipas_fio"))
print("fotos antes × depois (3 m):", sorted(os.path.basename(x) for x in glob.glob(os.path.join(EV, "BASE8*_3m_*.png"))))
corpos = set(re.search(r"CORPO [^:]*: ([^\n]*)", open(f, encoding="utf-8").read()).group(1) for f in ARQS if re.search(r"CORPO [^:]*: ", open(f, encoding="utf-8").read()))
print(f"corpos diferentes medidos: {len(corpos)} {sorted(corpos)}")
print("-- regressão do pedido 7 (pose nova na puxada):")
for f in sorted(glob.glob(os.path.join(M, "PUX8_*_resumo.txt")) + glob.glob(os.path.join(M, "FOTO8_*_resumo.txt"))):
    t = open(f, encoding="utf-8").read()
    enr = re.findall(r"([0-9,]+)s ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t); volta = re.findall(r"([0-9,]+)s VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+)", t)
    fim = re.findall(r"presas agora (\d+)", t)
    alvo = os.path.basename(f)[:-11].split("_", 1)[1]
    for e in enr:
        v = [x for x in volta if x[2] == e[2]]
        prov = e[1] == alvo
        print(f"  {os.path.basename(f)[:-11]}: {e[1]}{'' if prov else ' (enrosco natural de outra criança, só registro)'} pipa_id {e[2]} → {'mesma pipa de volta em %.0f s' % (f2(v[0][0]) - f2(e[0])) if v else 'NÃO voltou no período'}; presas no fim {fim}")
        if prov and not v: ok = False
    if fim and fim[-1] != "0": ok = False
print("-- foto do pedido 7 (criança puxando + pipa presa no mesmo quadro):")
for f in glob.glob(os.path.join(M, "FOTO8_*_resumo.txt")):
    for l in open(f, encoding="utf-8").read().splitlines():
        if "enquadramento" in l or "puxando_perto" in l or "nenhum ponto" in l or "pontos de foto" in l or "soltou" in l or "voltou_" in l: print("  " + l.strip()[:240])
# pegada (mão × carretel) com o ajuste: ≤ 8 mm e sem entrar, em todos os quadros do CRU8P
peg = True
for f in glob.glob(os.path.join(M, "CRU8P_*_resumo.txt")):
    L = re.findall(RX, open(f, encoding="utf-8").read())
    mc = max([f2(x[4]) for x in L], default=99.0); print(f"PEGADA {os.path.basename(f)[:-11]}: mão dentro do carretel máx {mc:.1f} mm em {len(L)} quadros")
    if not L or mc > 0.0: peg = False
print("PEGADA PASSOU" if peg and glob.glob(os.path.join(M, "CRU8P_*_resumo.txt")) else "PEGADA NÃO PASSOU")
print("BRACO PASSOU" if ok else "BRACO NÃO PASSOU")
