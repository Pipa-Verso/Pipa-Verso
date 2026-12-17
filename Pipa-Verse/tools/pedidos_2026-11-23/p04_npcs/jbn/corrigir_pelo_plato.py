# 26/11/2026 (ANDAR_NPCS): APLICA a correção da velocidade natural medida pelo PLATÔ da sola (jbd_tudo.sh 1 e 2), sem mais um ciclo só de medida.
# Lê medidas/jbn_<local>_agora_apoios.csv (colunas do platô: deslize_plato_m_s, frente_plato_mm, corpo_plato_mm) e, por caso, calcula
#   r = mediana(pé levado para a frente ÷ corpo andado no platô)   [+ = clipe lento para o corpo; − = rápido]
#   natural certa = natural usada × (1 − r)
# Casos: JOGADOR andando / JOGADOR correndo / NPCs andando (andar_jogador) / NPCs correndo. Não grava o caso que tiver menos de 10 platôs.
#   NPCs (sempre que |r| > 3 %): Personagem.NaturalAndarNovoNpc e Personagem.NaturalCorrerNpc (as duas já multiplicam pela escala de cada corpo).
#   JOGADOR (SÓ se o deslize dele no platô for > 0,10 m/s): andar = Jogador.VEL_CLIPE_ANDAR_NOVO; correr = Personagem.NaturalGenies["correr"] — é esse o
#     número que o jogador usa hoje (medido: ritmo 2,20 = teto a 5,2–6,2 m/s; com VEL_CLIPE_CORRER = 5,2 daria 1,0–1,2); o VEL_CLIPE_CORRER é só reserva.
#   TETO do ritmo do correr: se velocidade ÷ (natural certa × escala) passar do teto, sobe o teto para o valor medido + 10 % (NPC: PersonagemMovel.
#     RITMO_CORRER_MAX; jogador: o 2.2f de Jogador.cs:771). Nada de teto de velocidade do corpo.
# Só com a trava do Unity e o editor FECHADO. Cópias datadas em ../antes/; o desfazer troca de volta SÓ as linhas que este script trocou (lista em
# ../antes/corrigir_pelo_plato_desfazer.json), no arquivo como estiver na hora.
#   python -I corrigir_pelo_plato.py [locais…]            (padrão: P1Ja P1Jc P1Cr P2Ma P2Mb P2Mc)  -> imprime antes -> depois e GRAVA
#   python -I corrigir_pelo_plato.py --ensaio [locais…]   -> só imprime
#     --so-npc = não mexe no jogador; --sem-teto = não mexe no teto do ritmo do correr; --editor-aberto = quem chama garante play=False
#   python -I corrigir_pelo_plato.py --desfazer
#   python -I corrigir_pelo_plato.py --lod <local>        -> diz MANTER ou DESFAZER o patch do LOD (jbn_<local>_antes × _agora) — não grava nada
#   python -I corrigir_pelo_plato.py --piorou <locais de antes> -- <locais de depois>   -> sai com 1 se alguma mediana de platô piorou mais de 0,03 m/s
import os, sys, re, csv, json, shutil, subprocess, collections
AQUI = os.path.dirname(os.path.abspath(__file__))
M = os.environ.get("JBN_M") or os.path.normpath(os.path.join(AQUI, "..", "medidas"))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "antes"))
REG = os.path.join(ANTES, "corrigir_pelo_plato_desfazer.json")
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
MIN_PLATOS = 10


def med(v): v = sorted(v); return v[len(v) // 2] if v else float("nan")


def num(x):
    try: return float(x)
    except (TypeError, ValueError): return float("nan")


def ler(p):
    raw = open(p, "rb").read(); t = raw.decode("utf-8-sig"); return t.replace(CRLF, LF), raw.startswith(BOM), CRLF in t


def gravar(p, s, bom, crlf):
    if crlf: s = s.replace(LF, CRLF)
    open(p, "wb").write((BOM if bom else b"") + s.encode("utf-8"))


def platos(locais, est="agora", chave=None):
    """{caso: [(deslize, frente/corpo, vel_corpo, npc)]} — só linhas com platô."""
    C = collections.defaultdict(list)
    for loc in locais:
        p = os.path.join(M, f"jbn_{loc}_{est}_apoios.csv")
        if not os.path.exists(p): continue
        for L in csv.DictReader(open(p, encoding="utf-8"), delimiter=";"):
            d, fr, co, v = num(L.get("deslize_plato_m_s")), num(L.get("frente_plato_mm")), num(L.get("corpo_plato_mm")), num(L.get("vel_corpo"))
            if d != d or co != co or co < 20: continue
            tn = num(L.get("tempo_novo_pct"))
            if tn == tn and tn < 95: continue   # pose nova em menos de 95 % dos quadros: NPC fora do quadro / LOD manual — deslize falso
            if chave is not None and L.get("chave") != str(chave): continue
            cl = L["clipe_real"]; jog = L["npc"] == "JOGADOR"
            caso = ("jog_" if jog else "npc_") + ("andar" if cl == "andar_jogador" else "correr" if cl == "correr" else "")
            if caso.endswith("_"): continue
            C[caso].append((d, fr / co, v, L["npc"]))
    return C


def escalas(locais):
    """{npc: escala do corpo} = altura do pé no mundo ÷ altura local, do csv por quadro."""
    E = collections.defaultdict(list)
    for loc in locais:
        p = os.path.join(M, f"jbn_{loc}_agora.csv")
        if not os.path.exists(p): continue
        for L in csv.DictReader(open(p, encoding="utf-8"), delimiter=";"):
            if not L["fase"].startswith("npc:"): continue
            py = num(L.get("RightFoot_py"))
            if py == py and abs(py) > 0.03: E[L["fase"][4:]].append((num(L["RightFoot_y"]) - num(L["raiz_y"])) / py)
    return {n: med(v) for n, v in E.items() if v}


def unity_aberto():
    try: return "Unity.exe" in subprocess.run(["tasklist"], capture_output=True, text=True, errors="replace").stdout
    except OSError: return False


def valor(texto, padrao):
    m = re.findall(padrao, texto); assert len(m) == 1, (padrao, len(m)); return m[0]


def fps(loc, est):
    p = os.path.join(M, f"jbn_{loc}_{est}.fim")
    m = re.search(r"fps médio ([\d.]+)", open(p, encoding="utf-8").read()) if os.path.exists(p) else None
    return float(m.group(1)) if m else float("nan")


def main():
    a = sys.argv[1:]
    if "--desfazer" in a:
        reg = json.load(open(REG, encoding="utf-8")); arqs = {}
        for r in reversed(reg):
            p = os.path.join(S, r["arquivo"])
            if p not in arqs: arqs[p] = ler(p)
            s, bom, crlf = arqs[p]; assert s.count(r["novo"]) == 1, (r["arquivo"], r["novo"][:60], s.count(r["novo"])); arqs[p] = (s.replace(r["novo"], r["velho"]), bom, crlf)
        for p, (s, bom, crlf) in arqs.items(): gravar(p, s, bom, crlf)
        os.remove(REG); print(f"desfeito só nas {len(reg)} linhas trocadas"); return 0
    if "--perto-ruim" in a:   # sai com 1 se algum caso de NPC de perto, com 10 platôs ou mais, tiver a mediana acima de 0,10 m/s
        C = platos(a[a.index("--perto-ruim") + 1:]); ruim = False
        for caso in ("npc_andar", "npc_correr"):
            v = [x[0] for x in C.get(caso, [])]; r = len(v) >= MIN_PLATOS and med(v) > 0.10; ruim |= r
            print(f"{caso}: platô {med(v):.3f} m/s ({len(v)} platôs)" + ("  <- ACIMA DE 0,10" if r else "  (menos de 10 platôs: não decide)" if len(v) < MIN_PLATOS else ""))
        return 1 if ruim else 0
    if "--lod" in a:
        loc = a[a.index("--lod") + 1]
        if platos([loc], "agora", 0) or platos([loc], "agora", 1):   # janela ALTERNADA (alt=): a chave vem na coluna do apoio e o fps no .fim
            A0, A1 = platos([loc], "agora", 0), platos([loc], "agora", 1); pf = os.path.join(M, f"jbn_{loc}_agora.fim"); txt = open(pf, encoding="utf-8").read() if os.path.exists(pf) else ""
            mm = re.search(r"fps desligada \[[^\]]*\] mediana ([\d.]+|nan) \| ligada \[[^\]]*\] mediana ([\d.]+|nan)", txt); f0, f1 = (num(mm.group(1)), num(mm.group(2))) if mm else (float("nan"), float("nan"))
            x0 = [x[0] for v in A0.values() for x in v]; x1 = [x[0] for v in A1.values() for x in v]
            ok = len(x0) >= 5 and len(x1) >= 5 and med(x1) < med(x0) - 0.02 and not (f1 < f0 - 1.0)
            print(f"LOD {loc} (alternado): deslize no platô desligada {med(x0):.3f} ({len(x0)}) -> ligada {med(x1):.3f} ({len(x1)}) m/s; fps (mediana de 3 janelas) {f0:.1f} -> {f1:.1f} => {'MANTER' if ok else 'DESFAZER'}"); return 0 if ok else 1
        A0, A1 = platos([loc], "antes"), platos([loc], "agora")
        x0 = [x[0] for x in A0.get("npc_andar", [])]; x1 = [x[0] for x in A1.get("npc_andar", [])]; f0, f1 = fps(loc, "antes"), fps(loc, "agora")
        ok = len(x0) >= 5 and len(x1) >= 5 and med(x1) <= med(x0) - 0.05 and not (f1 < f0 - 1.0)
        print(f"LOD {loc}: deslize no platô {med(x0):.3f} ({len(x0)}) -> {med(x1):.3f} ({len(x1)}) m/s; fps {f0:.1f} -> {f1:.1f} => {'MANTER' if ok else 'DESFAZER'}"); return 0 if ok else 1
    if "--piorou" in a:
        i = a.index("--piorou"); k = a.index("--"); P0, P1 = platos(a[i + 1:k]), platos(a[k + 1:]); pior = False
        for caso in sorted(set(P0) | set(P1)):
            m0, m1 = med([x[0] for x in P0.get(caso, [])]), med([x[0] for x in P1.get(caso, [])]); ruim = m0 == m0 and m1 == m1 and m1 > m0 + 0.03; pior |= ruim
            print(f"{caso}: platô {m0:.3f} ({len(P0.get(caso, []))}) -> {m1:.3f} ({len(P1.get(caso, []))}) m/s" + ("  <- PIOROU" if ruim else ""))
        return 1 if pior else 0
    ensaio = "--ensaio" in a; so_npc = "--so-npc" in a; locais = [x for x in a if not x.startswith("--")] or ["P1Ja", "P1Jc", "P1Cr", "P2Ma", "P2Mb", "P2Mc"]
    C = platos(locais); E = escalas(locais)
    pers, jogd, mov = os.path.join(S, "Personagem.cs"), os.path.join(S, "Jogador.cs"), os.path.join(S, "Demo", "PersonagemMovel.cs")
    tp, tj, tm = ler(pers), ler(jogd), ler(mov)
    atual = {"npc_andar": float(valor(tp[0], r"NaturalAndarNovoNpc = ([\d.]+)f;")), "npc_correr": float(valor(tp[0], r"NaturalCorrerNpc = ([\d.]+)f;")),
             "jog_andar": float(valor(tj[0], r"VEL_CLIPE_ANDAR_NOVO = ([\d.]+)f;")), "jog_correr": float(valor(tp[0], r'\{ "correr", ([\d.]+)f \}'))}
    teto_npc = float(valor(tm[0], r"RITMO_CORRER_MAX = ([\d.]+)f")); teto_jog = float(valor(tj[0], r"scale = Mathf\.Clamp\(speed / natural, 0\.6f, ([\d.]+)f\);"))
    novo = dict(atual); trocas = []   # (arquivo relativo, velho, novo)
    print("caso | platôs | deslize no platô (mediana, m/s) | pé ÷ corpo (mediana) | natural usada -> certa | decisão")
    for caso in ("jog_andar", "jog_correr", "npc_andar", "npc_correr"):
        v = C.get(caso, []); n = len(v); d = med([x[0] for x in v]); r = med([x[1] for x in v]); certa = atual[caso] * (1 - r) if r == r else float("nan")
        if n < MIN_PLATOS: dec = f"NÃO GRAVO: só {n} platôs (mínimo {MIN_PLATOS})"
        elif not (0.5 <= 1 - r <= 2.0): dec = "NÃO GRAVO: correção fora de 0,5…2× (medida suspeita)"
        elif caso.startswith("jog") and so_npc: dec = "não mexo no jogador (--so-npc)"
        elif not d > 0.10: dec = "não mexo: deslize ≤ 0,10 m/s (já dentro do alvo)"
        elif abs(r) <= 0.03: dec = "já está certa (|pé ÷ corpo| ≤ 3 %)"
        else: novo[caso] = round(certa, 3); dec = "GRAVO"
        print(f"{caso} | {n} | {d:.3f} | {100 * r:+.1f} % | {atual[caso]:.3f} -> {certa:.3f} | {dec}")
    def f(x): return ("%.3f" % x).rstrip("0").rstrip(".") if "." in ("%.3f" % x) else "%.3f" % x
    if novo["npc_andar"] != atual["npc_andar"]: trocas.append(("Personagem.cs", f"NaturalAndarNovoNpc = {valor(tp[0], r'NaturalAndarNovoNpc = ([\d.]+)f;')}f;", f"NaturalAndarNovoNpc = {f(novo['npc_andar'])}f;"))
    if novo["npc_correr"] != atual["npc_correr"]: trocas.append(("Personagem.cs", f"NaturalCorrerNpc = {valor(tp[0], r'NaturalCorrerNpc = ([\d.]+)f;')}f;", f"NaturalCorrerNpc = {f(novo['npc_correr'])}f;"))
    if novo["jog_correr"] != atual["jog_correr"]: x = valor(tp[0], r'\{ "correr", ([\d.]+)f \}'); trocas.append(("Personagem.cs", '{ "correr", ' + x + 'f }', '{ "correr", ' + f(novo["jog_correr"]) + 'f }'))
    if novo["jog_andar"] != atual["jog_andar"]: trocas.append(("Jogador.cs", f"VEL_CLIPE_ANDAR_NOVO = {valor(tj[0], r'VEL_CLIPE_ANDAR_NOVO = ([\d.]+)f;')}f;", f"VEL_CLIPE_ANDAR_NOVO = {f(novo['jog_andar'])}f;"))
    # teto do ritmo do correr: o maior ritmo pedido (velocidade ÷ (natural × escala)) + 10 %, se passar do teto de hoje
    if len(C.get("npc_correr", [])) >= MIN_PLATOS and "--sem-teto" not in a:
        porn = collections.defaultdict(list)
        for d, r, v, n in C["npc_correr"]: porn[n].append(v)
        ped = max(med(v) / (novo["npc_correr"] * E.get(n, 0.85)) for n, v in porn.items())
        print(f"teto do ritmo do correr dos NPCs: maior ritmo pedido {ped:.2f}× (teto de hoje {teto_npc:.2f}×)" + (f" -> sobe para {ped * 1.1:.2f}×" if ped > teto_npc else " -> fica"))
        if ped > teto_npc: trocas.append((os.path.join("Demo", "PersonagemMovel.cs"), f"RITMO_CORRER_MAX = {valor(tm[0], r'RITMO_CORRER_MAX = ([\d.]+)f')}f", f"RITMO_CORRER_MAX = {f(min(4.0, ped * 1.1))}f"))
    if len(C.get("jog_correr", [])) >= MIN_PLATOS and "--sem-teto" not in a:
        ped = med([x[2] for x in C["jog_correr"]]) / novo["jog_correr"]
        print(f"teto do ritmo do correr do JOGADOR: ritmo pedido {ped:.2f}× (teto de hoje {teto_jog:.2f}×)" + (f" -> sobe para {ped * 1.1:.2f}×" if ped > teto_jog and novo['jog_correr'] != atual['jog_correr'] else " -> fica (só sobe junto com a natural do jogador)"))
        if ped > teto_jog and novo["jog_correr"] != atual["jog_correr"]:
            x = valor(tj[0], r"scale = Mathf\.Clamp\(speed / natural, 0\.6f, ([\d.]+)f\);"); trocas.append(("Jogador.cs", f"scale = Mathf.Clamp(speed / natural, 0.6f, {x}f);", f"scale = Mathf.Clamp(speed / natural, 0.6f, {f(min(4.0, ped * 1.1))}f);"))
    if not trocas: print("NADA A GRAVAR."); return 0
    if os.path.exists(REG) and not ensaio: print("JÁ HÁ uma correção gravada por este script (" + REG + "). Desfaça antes (--desfazer) ou rode com --ensaio. Nada foi alterado."); return 3
    for arq, v, n in trocas: print(f"   {arq}: {v}  ->  {n}")
    if ensaio: print("(ensaio: nada gravado)"); return 0
    if unity_aberto() and not os.environ.get("JBN_S") and "--editor-aberto" not in a: print("HÁ UNITY ABERTO: não gravo em Assets. Nada foi alterado."); return 2
    textos = {pers: tp, jogd: tj, mov: tm}; usados = set()
    for arq, v, n in trocas:
        p = os.path.join(S, arq); s, bom, crlf = textos[p]; assert s.count(v) == 1, (arq, v, s.count(v)); textos[p] = (s.replace(v, n), bom, crlf); usados.add(p)
    os.makedirs(ANTES, exist_ok=True)
    for p in usados: shutil.copyfile(p, os.path.join(ANTES, os.path.splitext(os.path.basename(p))[0] + "_2026-11-26_antes_corrigir_pelo_plato.cs")); gravar(p, *textos[p])
    json.dump([{"arquivo": arq, "velho": v, "novo": n} for arq, v, n in trocas], open(REG, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"GRAVADO: {len(trocas)} linha(s) em {len(usados)} arquivo(s). Desfazer: python -I {os.path.basename(__file__)} --desfazer"); return 0


sys.exit(main())
