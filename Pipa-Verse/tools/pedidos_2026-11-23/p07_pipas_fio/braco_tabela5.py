# P04_PELE_BRACO_5: tabela e veredito POR ITEM. Cada item imprime "MEDIU n quadros" antes de julgar; 0 medida = "SEM MEDIDA" (não
# aprova nem reprova). Linhas de veredito (lidas pelo roteiro): BRACO / LACO / FORA / PEGADA + " PASSOU" | " NÃO PASSOU" | " SEM MEDIDA".
#  BRAÇO (critério do coordenador, 25/11 ~09:30): CRU e BASE ≥ 90 quadros por criança; PUX = todos os quadros de ≥ 2 puxadas por
#          criança (sem mínimo de quadros); pele 0 em TODOS os quadros; NENHUMA junta do braço (ombro, cotovelo, punho, Twist) fora;
#          as demais juntas não entram (este medidor só mede as do braço; o tornozelo dos empinadores já sai na pose ORIGINAL — tarefa 4);
#          2 corpos × 2 crianças; provocadas com a
#          mesma pipa em ≤ 120 s (natural: só conta se observada ≥ 120 s), sem laço (≥ 3 enroscos), md5 do jogador intacto.
#  LAÇO  : criança no lugar do laço, ≤ 1 enrosco no mesmo gancho, nenhuma criança com > 2, mesma pipa de volta em ≤ 120 s e ≥ 60 s no ar,
#          varredura 0.
#  FORA  : criança fora da malha a < 12 m do gancho: mesma pipa de volta em ≤ 120 s e ≥ 60 s no ar, varredura 0.
#  PEGADA: CRU9P2 nos 2 corpos, folga mínima 1–8 mm (0 dentro).
import sys, re, os, glob
M = sys.argv[1]; f2 = lambda x: float(x.replace(",", "."))
RX = r"\n  ([0-9,]+)s clipe=(\S*) peso_pose=([0-9,]+)(.*?)\| braço_dentro_tronco=.*?mão_dentro_carretel=([0-9,]+)mm.*?PELE voltas: (\d+) dentro, prof ([0-9,]+)mm"
def ler(f): return open(f, encoding="utf-8").read() if os.path.exists(f) else ""
def corpo(t):
    m = re.search(r"CORPO [^:]*: ([^\n]*)", t); return m.group(1).strip().replace("_recorte", "") if m else "?"
def veredito(nome, ok, medidos): print(f"{nome} {'SEM MEDIDA' if not medidos else ('PASSOU' if ok else 'NÃO PASSOU')}")
def volta(t, n):
    vig = re.search(r"VIGIANDO " + re.escape(n) + r" \(pipa_id=(-?\d+)\)", t); vol = re.search(r"VOLTOU A EMPINAR " + re.escape(n) + r" pipa_id=(-?\d+) \(todas\) depois de ([0-9,]+) s", t)
    noar = max([f2(m.group(1)) for m in re.finditer(r"NO AR depois da volta: " + re.escape(n) + r" ficou ([0-9,]+) s", t)], default=0.0)
    return bool(vig and vol and vig.group(1) == vol.group(1)), (f2(vol.group(2)) if vol else None), noar
def varredura(t):
    m = re.search(r"VARREDURA [^:]*: (\d+) criança\(s\) (.*)", t); return (int(m.group(1)), m.group(0)[:200]) if m else (None, "sem registro")
LOG = ler(os.path.join(M, "b11_log.txt"))
def nao_coube(rot): return re.search(r"NÃO RODOU " + re.escape(rot) + r"[^\n]*", LOG)
def quadros_jogo(t):
    m = re.search(r"em (\d+) quadros \(editor\)", t); return int(m.group(1)) if m else 0
# ---------------------------------------------------------------- (1) BRAÇO
PARTE = os.environ.get("PARTE", "tudo"); _out = sys.stdout
if PARTE == "resto": sys.stdout = open(os.devnull, "w")   # a _6 não mede o braço: não imprime a seção
print("### (1) BRAÇO — pele braço × tronco (aplicar9: +14° no clipe / +4° na pose, só NPC)")
print("| Criança | Corpo | Modo | Quadros | PELE: quadros dentro | PELE máx. | juntas do braço FORA | abd ombro esq. |")
print("|---|---|---|---|---|---|---|---|")
okB = True; total = 0; corpos = {}
MIN = {"CRU": 90, "BASE": 90, "PUX": 1}; puxadas = {}
for f in sorted(glob.glob(os.path.join(M, "BASE9A_*_resumo.txt"))):   # ANTES (clipes originais, npc 0): só referência, não julga
    t = ler(f); L = re.findall(RX, t); n = os.path.basename(f)[7:-11]
    if L: print(f"| {n} | {corpo(t)} | ANTES (BASE, original) | {len(L)} | {sum(1 for x in L if int(x[5]) > 0)} | {max(f2(x[6]) for x in L):.1f} mm | {sum(1 for x in L if '(FORA)' in x[3])} | — |")
for modo in ("CRU", "BASE", "PUX"):
    for f in sorted(glob.glob(os.path.join(M, modo + "9_*_resumo.txt"))):
        nome = os.path.basename(f)[len(modo) + 2:-len("_resumo.txt")]
        if nome.endswith("_b"): continue
        t = ler(f) + ler(os.path.join(M, f"{modo}9_{nome}_b_resumo.txt")); L = re.findall(RX, t); c = corpo(t); total += len(L)
        if modo == "PUX": puxadas[nome] = sum(1 for g in (f, os.path.join(M, f"PUX9_{nome}_b_resumo.txt")) if re.findall(RX, ler(g)))
        print(f"{modo}9_{nome}: MEDIU {len(L)} quadros")
        if not L: print(f"| {nome} | {c} | {modo} | 0 (SEM MEDIDA) | — | — | — | — |"); okB = False; continue
        pd = sum(1 for x in L if int(x[5]) > 0); fora = sum(1 for x in L if "(FORA)" in x[3]); abd = [int(m) for x in L for m in re.findall(r"ombro_abd_Left=(-?\d+)", x[3])]
        print(f"| {nome} | {c} | {modo} | {len(L)} | {pd} | {max(f2(x[6]) for x in L):.1f} mm | {fora} | {min(abd)}–{max(abd)}° |")
        corpos.setdefault(c, set()).add(nome)
        if pd or fora or len(L) < MIN[modo]: okB = False
        if len(L) < MIN[modo]: print(f"  {nome} {modo}: só {len(L)} quadros (< {MIN[modo]})")
        if fora: print(f"  {nome} {modo}: juntas do braço fora: " + ", ".join(sorted(set(re.findall(r"(\w+=-?\d+)\(FORA\)", " ".join(x[3] for x in L))))[:8]))
for n, k in sorted(puxadas.items()):
    print(f"  PUX {n}: {k} puxada(s) medida(s) (precisa ≥ 2)")
    if k < 2: okB = False
if len(puxadas) < 2: print("  PUX: falta medir 2 crianças"); okB = False
cs = {k: v for k, v in corpos.items() if k != "?"}
print(f"corpos medidos: {len(cs)} — " + "; ".join(f"{k}: {sorted(v)}" for k, v in cs.items()))
if len(cs) < 2 or any(len(v) < 2 for v in cs.values()): print("  falta: 2 corpos × 2 crianças"); okB = False
print("-- regressão do pedido 7 na puxada (1 linha por criança):")
for f in sorted(glob.glob(os.path.join(M, "PUX9_*_resumo.txt"))):
    t = ler(f); rot = os.path.basename(f)[:-11]; alvo = rot.split("_", 1)[1].replace("_b", "")
    primeiro = {}
    for m in re.finditer(r"([0-9,]+)s ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t): primeiro.setdefault(m.group(2), (f2(m.group(1)), m.group(3)))
    voltou = {m.group(1): f2(m.group(3)) for m in re.finditer(r"VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+) \(todas\) depois de ([0-9,]+) s", t)}
    for m in re.finditer(r"([0-9,]+)s VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+) estado=", t):
        k = m.group(2)
        if k in primeiro and k not in voltou and m.group(3) == primeiro[k][1]: voltou[k] = f2(m.group(1)) - primeiro[k][0]
    semv = {m.group(1): f2(m.group(2)) for m in re.finditer(r"SEM VOLTA (\S+(?: \d)?) pipa_id=\S+ observada ([0-9,]+) s", t)}
    fim = re.findall(r"presas agora (\d+)", t)
    for k, (t0, pid) in primeiro.items():
        tipo = "provocada" if k == alvo else "natural"; n = len(re.findall(r"s ENROSCOU " + re.escape(k) + " ", t))
        if k in voltou: r = f"mesma pipa de volta em {voltou[k]:.0f} s"; falha = voltou[k] > 120
        elif k in semv: r = f"NÃO voltou; observado {semv[k]:.0f} s"; falha = tipo == "provocada" or semv[k] >= 120
        else: r = "sem registro de volta"; falha = tipo == "provocada"
        print(f"  {rot}: {k} ({tipo}) pipa_id {pid}: {r}; {n} enroscos{' (EM LAÇO)' if n >= 3 else ''}; presas no fim {fim[-1] if fim else '?'}{' → FALHA' if falha or n >= 3 else ''}")
        if falha or n >= 3: okB = False
    if fim and fim[-1] != "0": okB = False
t = ler(os.path.join(M, "b11_md5.txt")); a = re.search(r"originais antes:\n((?:.*\n){5})", t); d = re.search(r"originais depois[^\n]*\n((?:.*\n){5})", t)
igual = bool(a and d and a.group(1) == d.group(1)); print(f"md5 do jogador: {'INTACTO' if igual else 'MUDOU ou não conferido'}"); okB = okB and igual
veredito("BRACO", okB, total > 0)
sys.stdout = _out
if PARTE == "braco": sys.exit(0)   # a _5 só mede o braço
# ---------------------------------------------------------------- (2) LAÇO
print("### (2) LAÇO do pedido 7 (aplicar12 + aplicar10): a criança no lugar do laço, 300 s vigiada")
print("  " + ((ler(os.path.join(M, "b11_laco.txt")).strip().splitlines() or ["(sem registro do teste)"])[-1])[:240])
fl = sorted(glob.glob(os.path.join(M, "LACO9_*_resumo.txt"))); okL = True; nL = 0
for f in fl:
    t = ler(f); n = os.path.basename(f)[6:-11]; nL = quadros_jogo(t); print(f"LACO9_{n}: MEDIU {nL} quadros")
    gan = [(m.group(1), m.group(2), int(m.group(3))) for m in re.finditer(r"MESMO GANCHO (\S+(?: \d)?)@(\S+): (\d+) enrosco", t)]
    maxA = max([c for x, g, c in gan if x == n], default=0); maxT = max([c for x, g, c in gan], default=0)
    mesma, tv, noar = volta(t, n); v, vtxt = varredura(t)
    tl = ler(os.path.join(M, "b11_laco.txt")); posto = bool(re.search(r"posta (em|a) .*do gancho", tl)) and "não achada" not in tl
    print(f"  {n}: enroscos no mesmo gancho {maxA} (qualquer criança {maxT}); volta {'%.0f s' % tv if tv is not None else 'NÃO'}, mesma pipa {'SIM' if mesma else 'NÃO'}, no ar {noar:.0f} s; varredura: {vtxt}")
    for l in t.splitlines():
        if l.strip().startswith(n + " ") and "Rival:" in l: print("  contadores do Play inteiro: " + l.strip()[:200])
    if maxA > 1 or maxT > 2 or not mesma or tv is None or tv > 120 or noar < 60 or v != 0 or not posto: okL = False
    if not posto: print("  a criança NÃO foi posta no lugar do laço: não vale como prova")
if not fl: okL = False
if nao_coube("LACO9"): print("  " + nao_coube("LACO9").group(0)[:160] + " — a medida não rodou")
veredito("LACO", okL, nL > 0)
# ---------------------------------------------------------------- (3) FORA DA MALHA
print("### (3) FORA DA MALHA (aplicar12): criança posta sem malha a < 12 m do gancho, pipa presa; 180 s")
print("  " + ((ler(os.path.join(M, "b11_fora.txt")).strip().splitlines() or ["(sem registro do teste)"])[-1])[:240])
ff = sorted(glob.glob(os.path.join(M, "FORA9_*_resumo.txt"))); okF = True; nF = 0
for f in ff:
    t = ler(f); n = os.path.basename(f)[6:-11]; nF = quadros_jogo(t); print(f"FORA9_{n}: MEDIU {nF} quadros")
    mesma, tv, noar = volta(t, n); v, vtxt = varredura(t)
    posta = "FORA da malha" in ler(os.path.join(M, "b11_fora.txt"))
    print(f"  {n}: volta {'%.0f s' % tv if tv is not None else 'NÃO'}, mesma pipa {'SIM' if mesma else 'NÃO'}, no ar {noar:.0f} s; varredura: {vtxt}")
    if not mesma or tv is None or tv > 120 or noar < 60 or v != 0 or not posta: okF = False
    if not posta: print("  a criança NÃO foi posta fora da malha: não vale como prova")
if not ff: okF = False
if nao_coube("FORA9"): print("  " + nao_coube("FORA9").group(0)[:160] + " — a medida não rodou")
veredito("FORA", okF, nF > 0)
# ---------------------------------------------------------------- (4) PEGADA
print("### (4) PEGADA — mão × carretel sem a pose calculada (aplicar11, alvo 2–4 mm fora)")
okP = True; nP = 0
for f in sorted(glob.glob(os.path.join(M, "CRU9P2_*_resumo.txt"))):
    t = ler(f); m = re.search(r"PEGADA \(mão × carretel\): (\d+) quadros; folga mínima (-?[0-9,]+) mm", t)
    if not m: print(f"{os.path.basename(f)[:-11]}: MEDIU 0 quadros (SEM MEDIDA)"); okP = False; continue
    nP += int(m.group(1)); fm = f2(m.group(2)); print(f"{os.path.basename(f)[:-11]} ({corpo(t)}): MEDIU {m.group(1)} quadros, folga mínima {fm:.1f} mm ({'dentro' if fm < 0 else 'fora'})")
    if not (1.0 <= fm <= 8.0): okP = False
if nao_coube("CRU9P"): print("  " + nao_coube("CRU9P").group(0)[:160])
for f in sorted(glob.glob(os.path.join(M, "CRU9P_*_resumo.txt"))):
    t = ler(f)
    if "carretel de punho não esteve ativo" in t: print(f"  {os.path.basename(f)[:-11]}: a criança não estava empinando (carretel inativo) — medida não vale")
veredito("PEGADA", okP, nP > 0)
