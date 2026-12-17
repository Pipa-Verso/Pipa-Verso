# P04_PELE_BRACO_3: dois itens SEPARADOS ("uma correção por vez").
#  (1) BRAÇO (aplicar9 + aplicar10): pele braço×tronco 0 em TODOS os quadros, ≥ 100 quadros por criança em CRU/BASE/PUX, 2 corpos ×
#      2 crianças, 0 junta fora, regressão do pedido 7 (provocadas E naturais: a mesma pipa de volta em ≤ 120 s; enrosco natural
#      observado < 120 s = inconclusivo, não falha nem passa), 0 presas.  → "BRACO PASSOU" / "BRACO NÃO PASSOU"
#  (2) PEGADA (aplicar11): CRU8P2 em 1 criança de cada corpo, folga mínima da mão ao carretel entre 1 e 8 mm (0 dentro).
#      Sem quadro medido = "SEM MEDIDA" (nunca o valor inicial).  → "PEGADA PASSOU" / "PEGADA NÃO PASSOU"
# Uso: python braco_tabela3.py <pasta medidas>
import sys, re, os, glob
M = sys.argv[1]; okB = True; f2 = lambda x: float(x.replace(",", "."))
RX = r"\n  ([0-9,]+)s clipe=(\S*) peso_pose=([0-9,]+)(.*?)\| braço_dentro_tronco=.*?mão_dentro_carretel=([0-9,]+)mm.*?PELE voltas: (\d+) dentro, prof ([0-9,]+)mm"
def ler(f): return open(f, encoding="utf-8").read() if os.path.exists(f) else ""
def corpo(t):
    m = re.search(r"CORPO [^:]*: ([^\n]*)", t); return m.group(1).strip() if m else "?"
print("### (0) LAÇO do pedido 7 (aplicar12 + aplicar10): o Arthur no lugar do laço, 300 s vigiado")
okL = True; t = ler(os.path.join(M, "LACO9_Arthur_resumo.txt"))
print("  posto no teste: " + (ler(os.path.join(M, "b10_laco.txt")).strip().splitlines() or ["(sem registro)"])[-1][:240])
if not t: print("  SEM MEDIDA"); okL = False
else:
    gan = [(m.group(1), m.group(2), int(m.group(3))) for m in re.finditer(r"MESMO GANCHO (\S+(?: \d)?)@(\S+): (\d+) enrosco", t)]
    ar = [n for n, g, c in gan if n == "Arthur"]; maxA = max([c for n, g, c in gan if n == "Arthur"], default=0); maxT = max([c for n, g, c in gan], default=0)
    print(f"  enroscos no mesmo gancho em 300 s: Arthur máx {maxA}; qualquer criança máx {maxT} " + str([(n, g, c) for n, g, c in gan if c >= 2]))
    vig = re.search(r"VIGIANDO Arthur \(pipa_id=(-?\d+)\)", t); vol = re.search(r"VOLTOU A EMPINAR Arthur pipa_id=(-?\d+) \(todas\) depois de ([0-9,]+) s", t)
    noar = max([f2(m.group(1)) for m in re.finditer(r"NO AR depois da volta: Arthur ficou ([0-9,]+) s", t)], default=0.0)
    mesma = bool(vig and vol and vig.group(1) == vol.group(1))
    print(f"  Arthur: pipa_id {vig.group(1) if vig else '?'}; voltou ao ar: {('em ' + vol.group(2) + ' s, mesma pipa: ' + ('SIM' if mesma else 'NÃO')) if vol else 'NÃO'}; ficou no ar {noar:.0f} s seguidos")
    for l in t.splitlines():
        if l.strip().startswith("Arthur ") and "Rival:" in l: print("  contadores do Play inteiro: " + l.strip()[:200])
    if maxA > 1 or maxT > 2 or not mesma or noar < 60: okL = False
print("  -- fora da malha (criança posta sem malha a < 12 m do gancho, pipa presa; 180 s):")
print("  " + ((ler(os.path.join(M, "b10_laco.txt")).strip().splitlines() or [""])[-1])[:240])
ff = sorted(glob.glob(os.path.join(M, "FORA9_*_resumo.txt")))
if not ff: print("  SEM MEDIDA"); okL = False
for f in ff:
    t = ler(f); n = os.path.basename(f)[6:-11]
    vig = re.search(r"VIGIANDO " + re.escape(n) + r" \(pipa_id=(-?\d+)\)", t); vol = re.search(r"VOLTOU A EMPINAR " + re.escape(n) + r" pipa_id=(-?\d+) \(todas\) depois de ([0-9,]+) s", t)
    noar = max([f2(m.group(1)) for m in re.finditer(r"NO AR depois da volta: " + re.escape(n) + r" ficou ([0-9,]+) s", t)], default=0.0)
    mesma = bool(vig and vol and vig.group(1) == vol.group(1)); tv = f2(vol.group(2)) if vol else 999
    print(f"  {n}: voltou {'em %.0f s' % tv if vol else 'NÃO'}, mesma pipa {'SIM' if mesma else 'NÃO'}, no ar {noar:.0f} s seguidos")
    if not mesma or tv > 120 or noar < 60: okL = False
for f in sorted(glob.glob(os.path.join(M, "LACO9_*_resumo.txt")) + glob.glob(os.path.join(M, "FORA9_*_resumo.txt"))):
    m = re.search(r"VARREDURA [^:]*: (\d+) criança\(s\) (.*)", ler(f))
    print(f"  varredura {os.path.basename(f)[:-11]}: " + (m.group(0)[:200] if m else "sem registro"))
    if not m or m.group(1) != "0": okL = False
print("LACO PASSOU" if okL else "LACO NÃO PASSOU")
print("### (1) BRAÇO — pele braço × tronco (aplicar9 +14°/+4° só NPC; aplicar10 volta com tempo-limite)")
print("| Criança | Corpo | Modo | Quadros | PELE: quadros dentro | PELE máx. | juntas FORA | abd ombro esq. |")
print("|---|---|---|---|---|---|---|---|")
corpos = {}
for modo in ("CRU", "BASE", "PUX"):
    for f in sorted(glob.glob(os.path.join(M, modo + "9_*_resumo.txt"))):
        nome = os.path.basename(f)[len(modo) + 2:-len("_resumo.txt")]
        if nome.endswith("_b"): continue
        t = ler(f) + ler(os.path.join(M, f"{modo}9_{nome}_b_resumo.txt")); L = re.findall(RX, t); c = corpo(t)
        if not L: print(f"| {nome} | {c} | {modo} | 0 (sem medida) | — | — | — | — |"); okB = False; continue
        pd = sum(1 for x in L if int(x[5]) > 0); fora = sum(1 for x in L if "(FORA)" in x[3]); abd = [int(m) for x in L for m in re.findall(r"ombro_abd_Left=(-?\d+)", x[3])]
        print(f"| {nome} | {c} | {modo} | {len(L)} | {pd} | {max(f2(x[6]) for x in L):.1f} mm | {fora} | {min(abd)}–{max(abd)}° |")
        corpos.setdefault(c, set()).add(nome)
        if pd or fora or len(L) < 100: okB = False
        if len(L) < 100: print(f"  {nome} {modo}: só {len(L)} quadros (< 100)")
cs = {k: v for k, v in corpos.items() if k != "?"}
print(f"corpos medidos: {len(cs)} — " + "; ".join(f"{k}: {sorted(v)}" for k, v in cs.items()))
if len(cs) < 2 or any(len(v) < 2 for v in cs.values()): print("  falta: 2 corpos × 2 crianças"); okB = False
print("-- regressão do pedido 7 (a MESMA pipa_id volta ao ar em ≤ 120 s; provocadas e naturais; 1 linha por criança):")
for f in sorted(glob.glob(os.path.join(M, "PUX9_*_resumo.txt")) + glob.glob(os.path.join(M, "FOTO9_*_resumo.txt"))):
    t = ler(f); rot = os.path.basename(f)[:-11]; alvo = rot.split("_", 1)[1].replace("_b", "")
    primeiro = {}
    for m in re.finditer(r"([0-9,]+)s ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t): primeiro.setdefault(m.group(2), (f2(m.group(1)), m.group(3)))
    nenr = {k: len(re.findall(r"s ENROSCOU " + re.escape(k) + " ", t)) for k in primeiro}
    voltou = {m.group(1): f2(m.group(3)) for m in re.finditer(r"VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+) \(todas\) depois de ([0-9,]+) s", t)}
    for m in re.finditer(r"([0-9,]+)s VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+) estado=", t):   # formato antigo (só a criança da foto)
        k = m.group(2)
        if k in primeiro and k not in voltou and m.group(3) == primeiro[k][1]: voltou[k] = f2(m.group(1)) - primeiro[k][0]
    semv = {m.group(1): f2(m.group(2)) for m in re.finditer(r"SEM VOLTA (\S+(?: \d)?) pipa_id=\S+ observada ([0-9,]+) s", t)}
    fim = re.findall(r"presas agora (\d+)", t)
    for k, (t0, pid) in primeiro.items():
        tipo = "provocada" if k == alvo else "natural"
        if k in voltou: r = f"mesma pipa de volta em {voltou[k]:.0f} s" + ("" if voltou[k] <= 120 else " (> 120 s: FALHA)"); falha = voltou[k] > 120
        elif k in semv: r = f"NÃO voltou; observado {semv[k]:.0f} s depois do 1º enrosco" + (" → FALHA do pedido 7" if semv[k] >= 120 or tipo == "provocada" else " → inconclusivo (< 120 s)"); falha = semv[k] >= 120 or tipo == "provocada"
        else: r = "sem registro de volta"; falha = tipo == "provocada"
        extra = f"; {nenr[k]} enroscos no período" + (" (EM LAÇO)" if nenr[k] >= 3 else "")
        print(f"  {rot}: {k} ({tipo}) pipa_id {pid}: {r}{extra}; presas no fim {fim[-1] if fim else '?'}")
        if falha or nenr[k] >= 3: okB = False
    if fim and fim[-1] != "0": okB = False
f = os.path.join(M, "b10_md5.txt")
if os.path.exists(f):
    t = ler(f); a = re.search(r"originais antes:\n((?:.*\n){5})", t); d = re.search(r"originais depois[^\n]*\n((?:.*\n){5})", t)
    igual = a and d and a.group(1) == d.group(1); print(f"md5 do jogador (clipes, pose, Jogador.cs, DigoNovoVisual): {'INTACTO' if igual else 'MUDOU ou não conferido'}"); okB = okB and bool(igual)
print("BRACO PASSOU" if okB else "BRACO NÃO PASSOU")
print("### (2) PEGADA — mão × carretel sem a pose calculada (aplicar11, ajuste medido, alvo 2–4 mm fora)")
okP = True; tem = False
for f in sorted(glob.glob(os.path.join(M, "CRU9P2_*_resumo.txt"))):
    t = ler(f); m = re.search(r"PEGADA \(mão × carretel\): (\d+) quadros; folga mínima (-?[0-9,]+) mm", t); tem = True
    if not m: print(f"  {os.path.basename(f)[:-11]}: SEM MEDIDA"); okP = False; continue
    fm = f2(m.group(2)); print(f"  {os.path.basename(f)[:-11]} ({corpo(t)}): {m.group(1)} quadros, folga mínima {fm:.1f} mm ({'dentro' if fm < 0 else 'fora'})")
    if not (1.0 <= fm <= 8.0): okP = False
print("PEGADA PASSOU" if okP and tem else "PEGADA NÃO PASSOU")
EV = os.path.normpath(os.path.join(M, "..", "..", "..", "..", "production", "qa", "evidence", "pedidos_2026-11-23", "p07_pipas_fio"))
print("-- fotos 3 m (antes × depois) e do pedido 7:")
for f in sorted(glob.glob(os.path.join(M, "BASE9*_resumo.txt")) + glob.glob(os.path.join(M, "FOTO9_*_resumo.txt"))):
    for l in ler(f).splitlines():
        if "_3m_" in l or "enquadramento" in l or "NÃO salva" in l or "puxando_perto" in l: print("  " + l.strip()[:220])
