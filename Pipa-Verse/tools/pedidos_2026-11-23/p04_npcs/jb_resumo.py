# 25/11/2026 (JOGADOR-BIO): resumo ANTES × AGORA por clipe e por junta, a partir do CSV do Play (jb_medir.cs com "proto":
# 1ª passada com LimiteTornozeloJogador.Ligado = false = como estava no HEAD; 2ª passada, fases "+limite", com o limite ligado).
# Reusa jb_analisar.py (a classe Biomecanica original, sem alterar). Uso: python -I jb_resumo.py <jb_TAG.csv> <jb_TAG_npcs.csv> <saida.txt>
import sys, csv, collections, os
AQUI = os.path.dirname(os.path.abspath(__file__))
fonte = open(os.path.join(AQUI, "jb_analisar.py"), encoding="utf-8").read().rsplit("\nmain()", 1)[0]
ns = {}; exec(compile(fonte, "jb_analisar.py", "exec"), ns)
Esqueleto, Biomecanica, LIMITES, base = ns["Esqueleto"], ns["Biomecanica"], ns["LIMITES"], ns["base"]


def medir(arq):
    """devolve [(linha, medidas, fora)] de todos os quadros."""
    bios = {}; out = []
    for L in csv.DictReader(open(arq, encoding="utf-8"), delimiter=";"):
        if L["fase"].startswith("REST"):
            e = Esqueleto()
            if e.por(L): bios[L["fase"][5:]] = (e, Biomecanica(e))
            continue
        ch = L["fase"][4:] if L["fase"].startswith("npc:") else ""
        if ch not in bios: continue
        e, b = bios[ch]
        if not e.por(L): continue
        m = b.medir(); out.append((L, m, b.fora(m)))
    return out


def tabela(quadros, chave):
    """chave(L) -> (grupo, lado 'antes'/'agora'); devolve {grupo: {lado: {q, fora, qfora, mm{junta_base:(min,max)}, foraj{junta:[v]}}}}"""
    T = collections.OrderedDict()
    for L, m, f in quadros:
        g, lado = chave(L); d = T.setdefault(g, {}).setdefault(lado, {"q": 0, "fora": 0, "qfora": 0, "mm": {}, "foraj": {}})
        d["q"] += 1; d["fora"] += len(f); d["qfora"] += 1 if f else 0
        for k, v in m.items():
            a = d["mm"].get(base(k)); d["mm"][base(k)] = (v, v) if a is None else (min(a[0], v), max(a[1], v))
        for k, v, _ in f: d["foraj"].setdefault(k, []).append(v)
    return T


def main():
    arq, arqn, saida = sys.argv[1:4]
    Q = medir(arq); N = medir(arqn)
    lado = lambda L: "agora" if L["fase"].endswith("+limite") else "antes"
    fim = arq[:-4] + ".fim"; extra = open(fim, encoding="utf-8").read().strip() if os.path.exists(fim) else ""
    o = [f"BIOMECÂNICA DO JOGADOR — AO VIVO, EM PLAY (25/11/2026; JOGADOR-BIO) — dados: {os.path.basename(arq)}",
         "LIMITES EXATOS DA LEI: o limite da perna age em −20° (extensão do quadril), ±60° (rotação do quadril) e ±45° (pé fora do plano), sem margem.",
         "Contadores do jogo neste Play (" + os.path.basename(fim) + "): " + (extra[extra.find("limite agiu"):] if "limite agiu" in extra else "—"),
         "A medida anterior (Play das 20:06–20:11, limite com 1° de margem: −19/59/44) está em medidas/jb_p2.csv / jb_p2.txt e no commit 36e330200.",
         "Medida: a classe Biomecanica de tools/animacao/biomecanica.py, SEM alterar (folga 0,5°), rodada por tools/pedidos_2026-11-23/p04_npcs/jb_analisar.py",
         "sobre os ossos gravados por quadro por tools/ue/rs/jb_medir.cs no avatar VISÍVEL do jogador (o AvatarJogador do Jogo — JogoDemo.cs:34; raiz a 0,00 m do",
         "jogador), na pose final do quadro (depois do Animator, do IK dos pés, da pose calculada e de todos os LateUpdate).",
         "ANTES = 1ª passada, LimiteTornozeloJogador.Ligado = false (pernas como no HEAD; o limite do tornozelo que já existia continua ligado).",
         "AGORA = 2ª passada do MESMO Play, Ligado = true (o padrão do jogo): limite da extensão/rotação do quadril e do pé fora do plano da perna.",
         f"Dados brutos: medidas/{os.path.basename(arq)} (jogador) e medidas/{os.path.basename(arqn)} (NPCs perto, 1ª passada).",
         "A versão anterior deste arquivo (19:44, clipes amostrados a 30/s) está no git (commit 9b6e5b6e1). Ela procurava o avatar com",
         "FindFirstObjectByType<AvatarJogador>; no Play das 20:00 essa mesma procura devolveu um avatar parado em (−34,5; 6,0; −15,4) com o jogador em",
         "(752; 1,2; 38) — os NPCs também têm o componente. Não está provado qual avatar a medida das 19:44 pegou; os números dela não são do jogador ao vivo.",
         "LIMITES DESTA PROVA: um Play, um lugar (Campão, chão plano), 8 s por fase a ~20 quadros/s; não mede escada, nado, pulo, luta, bike/skate nem cenas.",
         ""]
    for nome, qs in (("ANTES", [x for x in Q if lado(x[0]) == "antes"]), ("AGORA", [x for x in Q if lado(x[0]) == "agora"])):
        o.append(f"{nome}: quadros {len(qs)}; medidas junta×quadro {sum(len(m) for _, m, _ in qs)}; FORA {sum(len(f) for _, _, f in qs)} (em {sum(1 for _, _, f in qs if f)} quadros)")
    o.append("(todos os quadros gravados entram, inclusive os de transição entre as fases)"); o.append("")

    o.append("1) QUAL CLIPE O JOGADOR TOCA (nome do clipe do Personagem em cada quadro da fase; TemAndarNovo lido em cada quadro)")
    F = collections.OrderedDict()
    for L, m, f in Q:
        if L["fase"].startswith("trans:"): continue
        d = F.setdefault(L["fase"], {"anim": collections.Counter(), "tem": collections.Counter(), "pp": [], "ppp": [], "vel": [], "acao": collections.Counter()})
        d["anim"][L["anim"]] += 1; d["tem"][L["tem_andar_novo"]] += 1; d["pp"].append(float(L["pose_peso"])); d["ppp"].append(float(L["pose_peso_pernas"])); d["vel"].append(float(L["vel"])); d["acao"][L["acao_pipa"] + "/" + L["estado_pipa"]] += 1
    for k, d in F.items():
        o.append(f"   {k}: clipe {', '.join(f'{a}×{n}' for a, n in d['anim'].most_common())}; TemAndarNovo {', '.join(f'{a}×{n}' for a, n in d['tem'].most_common())}; "
                 f"pipa {', '.join(f'{a}×{n}' for a, n in d['acao'].most_common())}; peso da pose calculada {min(d['pp']):.2f}…{max(d['pp']):.2f} (pernas {min(d['ppp']):.2f}…{max(d['ppp']):.2f}); velocidade {min(d['vel']):.2f}…{max(d['vel']):.2f} m/s")
    o.append('   "andar_forcado": só no teste, o campo Jogador.andarNovo foi posto em 0 para o jogador tocar "andar" (o clipe dos moradores) e provar que o limite age nele.')
    o.append("")

    o.append("2) POR CLIPE: quadros e FORA, antes × agora (com as transições)")
    T = tabela(Q, lambda L: (L["anim"], lado(L)))
    for g, d in T.items():
        for l in ("antes", "agora"):
            x = d.get(l)
            if not x: continue
            o.append(f"   {g} — {l}: quadros {x['q']}; fora {x['fora']} (em {x['qfora']} quadros)" + ("" if not x["foraj"] else ": " + "; ".join(f"{k} {len(v)} quadros {min(v):+.1f}…{max(v):+.1f}° (limite {LIMITES[base(k)][0]}…{LIMITES[base(k)][1]})" for k, v in sorted(x["foraj"].items()))))
    o.append("")

    o.append("3) POR CLIPE E POR JUNTA: mín…máx (graus; o pior dos dois lados), antes | agora, e o limite da lei")
    for g, d in T.items():
        o.append(f"   --- {g}")
        for j in LIMITES:
            a = d.get("antes", {}).get("mm", {}).get(j); b = d.get("agora", {}).get("mm", {}).get(j); lo, hi = LIMITES[j]
            fa = "—" if a is None else f"{a[0]:+.1f}…{a[1]:+.1f}"; fb = "—" if b is None else f"{b[0]:+.1f}…{b[1]:+.1f}"
            ruim = lambda r: r is not None and (r[0] < lo - 0.5 or r[1] > hi + 0.5)
            o.append(f"      {j:<18} antes {fa:<16} | agora {fb:<16} | lei {lo}…{hi}" + ("   <- FORA antes" if ruim(a) else "") + ("   <- FORA AGORA" if ruim(b) else ""))
    o.append("")

    o.append('4) NPCs AO VIVO no mesmo Play (1ª passada), quadros em que o clipe do Personagem começa com "andar" (correção dos NPCs é de outro agente)')
    TN = tabela(N, lambda L: (L["fase"][4:] + " — clipe " + L["anim"], "antes"))
    for g, d in TN.items():
        x = d["antes"]; mm = x["mm"]
        o.append(f"   {g}: quadros {x['q']}; fora {x['fora']} (em {x['qfora']} quadros); tornozelo {mm['tornozelo'][0]:+.1f}…{mm['tornozelo'][1]:+.1f}; joelho_rot {mm['joelho_rot'][0]:+.1f}…{mm['joelho_rot'][1]:+.1f}; "
                 f"quadril_rot {mm['quadril_rot'][0]:+.1f}…{mm['quadril_rot'][1]:+.1f}; quadril_flex {mm['quadril_flex'][0]:+.1f}…{mm['quadril_flex'][1]:+.1f}"
                 + ("" if not x["foraj"] else " | FORA: " + "; ".join(f"{k} {len(v)} quadros {min(v):+.1f}…{max(v):+.1f}°" for k, v in sorted(x["foraj"].items()))))
    open(saida, "w", encoding="utf-8").write("\n".join(o) + "\n")
    sys.stdout.reconfigure(encoding="utf-8"); print("\n".join(o))


main()
