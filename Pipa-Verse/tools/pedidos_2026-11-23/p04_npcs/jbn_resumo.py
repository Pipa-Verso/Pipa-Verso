# 25/11/2026 (JOGADOR-BIO / NPCs): biomecânica ao vivo dos NPCs que andam, ANTES × AGORA (chave LimitePernasNpc.LigadoNpc no mesmo Play).
# Reusa jb_analisar.py (a classe Biomecanica original). Uso: python -I jbn_resumo.py <pasta medidas> <saida.txt> <local1> [<local2> ...]
#   lê medidas/jbn_<local>_antes.csv, jbn_<local>_agora.csv, sola_jbn_<local>_antes.csv e sola_jbn_<local>_agora.csv (p04_sola.cs, se houver).
import sys, csv, collections, os
AQUI = os.path.dirname(os.path.abspath(__file__))
fonte = open(os.path.join(AQUI, "jb_analisar.py"), encoding="utf-8").read().rsplit("\nmain()", 1)[0]
ns = {}; exec(compile(fonte, "jb_analisar.py", "exec"), ns)
Esqueleto, Biomecanica, LIMITES, base = ns["Esqueleto"], ns["Biomecanica"], ns["LIMITES"], ns["base"]
PERNA = ("tornozelo", "joelho_rot", "quadril_rot", "quadril_flex")


def medir(arq):
    bios = {}; out = []
    if not os.path.exists(arq): return out
    for L in csv.DictReader(open(arq, encoding="utf-8"), delimiter=";"):
        if L["fase"].startswith("REST"):
            e = Esqueleto()
            if e.por(L): bios[L["fase"][5:]] = (e, Biomecanica(e))
            continue
        ch = L["fase"][4:]
        if ch not in bios: continue
        e, b = bios[ch]
        if not e.por(L): continue
        m = b.medir(); out.append((L, m, b.fora(m)))
    return out


def deslize(linhas):
    """Velocidade horizontal (m/s) do TORNOZELO do pé de apoio em relação ao chão, e a do corpo. Pé de apoio = o tornozelo que, nos dois
    quadros seguidos, está a até 15 mm da altura mínima dele (acima da raiz) neste NPC. Devolve (mediana, p90, n, mediana do corpo) ou None."""
    if not linhas or "RightFoot_wx" not in linhas[0]: return None
    P = [(float(L["t"]), float(L["raiz_x"]), float(L["raiz_y"]), float(L["raiz_z"]),
          float(L["RightFoot_y"]), float(L["RightFoot_wx"]), float(L["RightFoot_wz"]), float(L["LeftFoot_y"]), float(L["LeftFoot_wx"]), float(L["LeftFoot_wz"])) for L in linhas]
    mn = [min(p[4] - p[2] for p in P), min(p[7] - p[2] for p in P)]; v = []; corpo = []
    for a, b in zip(P, P[1:]):
        dt = b[0] - a[0]
        if dt <= 1e-4 or dt > 0.25: continue
        corpo.append(((b[1] - a[1]) ** 2 + (b[3] - a[3]) ** 2) ** 0.5 / dt)
        for k, (iy, ix, iz) in enumerate(((4, 5, 6), (7, 8, 9))):
            if a[iy] - a[2] <= mn[k] + 0.015 and b[iy] - b[2] <= mn[k] + 0.015: v.append(((b[ix] - a[ix]) ** 2 + (b[iz] - a[iz]) ** 2) ** 0.5 / dt)
    if len(v) < 5: return None
    v.sort(); corpo.sort()
    return v[len(v) // 2], v[int(len(v) * 0.9)], len(v), corpo[len(corpo) // 2]


def apoio(linhas):
    """DESLIZE POR APOIO (25/11 23:50; a animação dos NPCs pode atualizar quadro sim, quadro não pelo LOD, então a conta por quadro engana):
    cada APOIO = sequência de 0,20 s ou mais em que o tornozelo de um pé fica a até 30 mm da altura mínima dele (acima da raiz) neste NPC;
    deslize do apoio = quanto esse tornozelo andou no chão do começo ao fim da sequência ÷ a duração (m/s). Devolve
    (mediana, pior, nº de apoios, passo do pé direito em m, velocidade mediana do corpo) ou None."""
    if len(linhas) < 12 or "RightFoot_wx" not in linhas[0]: return None
    P = [(float(L["t"]), float(L["raiz_x"]), float(L["raiz_y"]), float(L["raiz_z"]),
          float(L["RightFoot_y"]), float(L["RightFoot_wx"]), float(L["RightFoot_wz"]), float(L["LeftFoot_y"]), float(L["LeftFoot_wx"]), float(L["LeftFoot_wz"])) for L in linhas]
    z = [float(L["RightFoot_pz"]) for L in linhas]; corpo = sorted(((b[1] - a[1]) ** 2 + (b[3] - a[3]) ** 2) ** 0.5 / (b[0] - a[0]) for a, b in zip(P, P[1:]) if 1e-4 < b[0] - a[0] <= 0.25)
    v = []
    for iy, ix, iz in ((4, 5, 6), (7, 8, 9)):
        mn = sorted(p[iy] - p[2] for p in P)[max(0, len(P) // 50)]   # mínimo sem o 2 % mais baixo (saltos)
        ini = None
        for i, p in enumerate(P + [None]):
            baixo = p is not None and p[iy] - p[2] <= mn + 0.03 and (i == 0 or p[0] - P[i - 1][0] <= 0.25)
            if baixo and ini is None: ini = i
            elif not baixo and ini is not None:
                a, b = P[ini], P[i - 1]; ini = None if p is None or not (p[iy] - p[2] <= mn + 0.03) else i
                if b[0] - a[0] >= 0.20: v.append(((b[ix] - a[ix]) ** 2 + (b[iz] - a[iz]) ** 2) ** 0.5 / (b[0] - a[0]))
    if not v: return (float("nan"), float("nan"), 0, max(z) - min(z), corpo[len(corpo) // 2] if corpo else 0.0)
    v.sort()
    return v[len(v) // 2], v[-1], len(v), max(z) - min(z), corpo[len(corpo) // 2] if corpo else 0.0


def estado(linhas):
    """tela %, grafo tocando %, tempo do clipe avança %, ritmo mediano, peso das pernas da pose (mediana) — colunas novas do jb_npcs.cs."""
    if not linhas or linhas[0].get("tem_andar_novo") not in ("0", "1"): return ""
    n = len(linhas); tela = sum(1 for L in linhas if L["tem_andar_novo"] == "1"); toca = sum(1 for L in linhas if L["no_chao"] == "1")
    tp = [float(L["pose_peso"]) for L in linhas]; av = sum(1 for a, b in zip(tp, tp[1:]) if abs(b - a) > 1e-5)
    rit = sorted(float(L["vel"]) for L in linhas); pr = sorted(float(L["pose_peso_pernas"]) for L in linhas)
    return f"na tela {100 * tela // n}%; grafo tocando {100 * toca // n}%; tempo do clipe avança em {100 * av // max(1, n - 1)}% dos quadros; ritmo {rit[n // 2]:.2f}×; peso das pernas da pose {pr[n // 2]:.2f}; "


def por_npc(Q):
    T = collections.OrderedDict()
    for L, m, f in Q:
        d = T.setdefault(L["fase"][4:], {"q": 0, "fora": 0, "qfora": 0, "mm": {}, "foraj": {}, "anim": collections.Counter(), "real": collections.Counter(), "extra": L["pose_clipe"], "pe": [], "linhas": []})
        d["q"] += 1; d["fora"] += len(f); d["qfora"] += 1 if f else 0; d["anim"][L["anim"]] += 1; d["real"][L["acao_pipa"]] += 1; d["linhas"].append(L)
        d["pe"].append(min(float(L[c]) - float(L["raiz_y"]) for c in ("RightFoot_y", "RightToeBase_y", "LeftFoot_y", "LeftToeBase_y")))
        for k, v in m.items():
            a = d["mm"].get(base(k)); d["mm"][base(k)] = (v, v) if a is None else (min(a[0], v), max(a[1], v))
        for k, v, _ in f: d["foraj"].setdefault(k, []).append(v)
    return T


def sola(arq):
    r = collections.defaultdict(list)
    if not os.path.exists(arq): return r
    for L in csv.DictReader(open(arq, encoding="utf-8"), delimiter=";"):
        try: r[L["nome"]].append((float(L["folga"]), L["clipe"]))
        except (ValueError, KeyError): pass
    return r


def linha(nome, x):
    mm = x["mm"]; ls = x.get("linhas") or []; d = apoio(ls) if ls and "RightFoot_wx" in ls[0] and ls[0].get("tem_andar_novo") in ("0", "1") else None
    if d is None: d0 = deslize(ls)
    return (f"      {nome}: rótulo {', '.join(f'{a}×{n}' for a, n in x['anim'].most_common())}; clipe REAL {', '.join(f'{a}×{n}' for a, n in x['real'].most_common())} [{x['extra']}]; quadros {x['q']}; fora {x['fora']} (em {x['qfora']} quadros); "
            + estado(ls)
            + ((("DESLIZE sem medida; " if d0 is None else f"DESLIZE do pé de apoio: mediana {d0[0]:.3f} m/s, p90 {d0[1]:.3f} m/s ({d0[2]} pares de quadros; corpo a {d0[3]:.2f} m/s); ")) if d is None else
               f"PASSO do pé {d[3]:.2f} m; corpo a {d[4]:.2f} m/s; DESLIZE por apoio: mediana {d[0]:.3f} m/s, pior {d[1]:.3f} m/s ({d[2]} apoios); ")
            + "; ".join(f"{j} {mm[j][0]:+.1f}…{mm[j][1]:+.1f}" for j in PERNA)
            + f"; osso do pé mais baixo acima da raiz {min(x['pe']) * 1000:+.0f}…{max(x['pe']) * 1000:+.0f} mm"
            + ("" if not x["foraj"] else " | FORA: " + "; ".join(f"{k} {len(v)} quadros {min(v):+.1f}…{max(v):+.1f}° (lei {LIMITES[base(k)][0]}…{LIMITES[base(k)][1]})" for k, v in sorted(x["foraj"].items()))))


def main():
    M, saida, locais = sys.argv[1], sys.argv[2], sys.argv[3:]
    o = ["BIOMECÂNICA DOS NPCs QUE ANDAM — AO VIVO, EM PLAY (25/11/2026; JOGADOR-BIO)",
         "Medida: classe Biomecanica de tools/animacao/biomecanica.py, SEM alterar (folga 0,5°), sobre os ossos gravados por quadro por tools/ue/rs/jb_npcs.cs",
         "no avatar visível de cada NPC (pose final do quadro), só nos quadros em que o clipe do Personagem começa com \"andar\".",
         os.environ.get("JBN_CHAVE", "ANTES = LimitePernasNpc.LigadoNpc = false; AGORA = true (o padrão do jogo), no MESMO Play, mesmo lugar, um depois do outro."),
         "[rota=…] = Morador.rotaPropria; [andarGenies=…] = componente AndarGenies ligado; [limite=…] = LimitePernasNpc ligado ao Animator medido.", ""]
    tot = {"antes": [0, 0, 0], "agora": [0, 0, 0]}; corpo = []
    for loc in locais:
        corpo.append(f"== LOCAL {loc}")
        for est in ("antes", "agora"):
            Q = medir(os.path.join(M, f"jbn_{loc}_{est}.csv")); vivos = [x for x in Q if not x[0]["fase"].startswith("npc:CLIPE CRU")]; crus = [x for x in Q if x[0]["fase"].startswith("npc:CLIPE CRU")]
            tot[est][0] += len(vivos); tot[est][1] += sum(len(f) for _, _, f in vivos); tot[est][2] += len({L["fase"] for L, _, _ in vivos})
            fim = os.path.join(M, f"jbn_{loc}_{est}.fim"); corpo.append(f"   {est.upper()}: {open(fim, encoding='utf-8').read().strip()[:160] if os.path.exists(fim) else 'SEM MEDIDA'}")
            for nome, x in por_npc(vivos).items(): corpo.append(linha(nome, x))
            S = sola(os.path.join(M, f"sola_jbn_{loc}_{est}.csv"))
            if S: corpo.append("      SOLA NA MALHA (p04_sola.cs; folga = vértice mais baixo do calçado − chão; <0 = dentro do chão), mm: " + "; ".join(f"{n} {min(v[0] for v in vs) * 1000:+.0f}…{max(v[0] for v in vs) * 1000:+.0f} ({len(vs)} medidas)" for n, vs in sorted(S.items())))
            for nome, x in por_npc(crus).items(): corpo.append("   CLIPE CRU (sem ajuste de pés, sem AndarGenies) —" + linha(nome, x).strip())
    for est in ("antes", "agora"): o.append(f"{est.upper()}: NPCs {tot[est][2]}; quadros {tot[est][0]}; FORA {tot[est][1]}")
    o.append(""); o += corpo
    open(saida, "w", encoding="utf-8").write("\n".join(o) + "\n")
    sys.stdout.reconfigure(encoding="utf-8"); print("\n".join(o))


main()
