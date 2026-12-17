# 26/11/2026 (ANDAR_NPCS): resumo do Play do jbq_tudo.sh — deslize por PONTO FIXO da sola (jbn_<local>_agora_apoios.csv), sola×chão por quadro
# (colunas folgaE_mm/folgaD_mm do jbn_<local>_agora.csv) e Biomecanica (classe original, via jb_analisar.py), por NPC e por clipe real.
# Uso: python -I -X utf8 jbq_resumo.py <pasta medidas> <saida.txt> <local1> [<local2> ...]
import os, sys, csv, collections
AQUI = os.path.dirname(os.path.abspath(__file__))
fonte = open(os.path.join(AQUI, "jb_analisar.py"), encoding="utf-8").read().rsplit("\nmain()", 1)[0]
ns = {}; exec(compile(fonte, "jb_analisar.py", "exec"), ns)
Esqueleto, Biomecanica, LIMITES, base = ns["Esqueleto"], ns["Biomecanica"], ns["LIMITES"], ns["base"]


def med(v): v = sorted(v); return v[len(v) // 2] if v else float("nan")


def main():
    M, saida, locais = sys.argv[1], sys.argv[2], sys.argv[3:]
    global FIMS, DESC; FIMS = []; DESC = [0]; A = collections.defaultdict(list); F = collections.defaultdict(list); B = collections.defaultdict(lambda: [0, 0, collections.Counter()]); dist = collections.defaultdict(list)
    for item in locais:
        loc, est = (item.split(":") + ["agora"])[:2]; marca = "" if est == "agora" else " [" + est.upper() + ": chave desligada]"
        pa = os.path.join(M, f"jbn_{loc}_{est}_apoios.csv")
        if os.path.exists(pa):
            for L in csv.DictReader(open(pa, encoding="utf-8"), delimiter=";"):
                try:
                    tnp = float(L.get("tempo_novo_pct") or "nan")
                    if tnp == tnp and tnp < 95: DESC[0] += 1; continue
                    c = float(L.get("deslize_central_m_s") or "nan"); pl = float(L.get("deslize_plato_m_s") or "nan"); fr = float(L.get("frente_plato_mm") or "nan"); co = float(L.get("corpo_plato_mm") or "nan"); ps = float(L.get("plato_s") or "nan")
                    A[(L["npc"] + marca, L["clipe_real"])].append((float(L["deslize_m_s"]), float(L["duracao_s"]), float(L["desloc_mm"]), float(L["vel_corpo"]), c, pl, (fr / co if co == co and co > 5 else float("nan")), ps))
                except ValueError: pass
        pq = os.path.join(M, f"jbn_{loc}_{est}.csv"); fim = os.path.join(M, f"jbn_{loc}_{est}.fim")
        if os.path.exists(fim): FIMS.append(f"{loc} {est}: " + (open(fim, encoding="utf-8").read().strip().split("apoios medidos pela sola")[-1][:330]))
        if not os.path.exists(pq): continue
        bios = {}
        for L in csv.DictReader(open(pq, encoding="utf-8"), delimiter=";"):
            if L["fase"].startswith("REST"):
                e = Esqueleto()
                if e.por(L): bios[L["fase"][5:]] = (e, Biomecanica(e))
                continue
            n = L["fase"][4:]; ch = (n + marca, L["acao_pipa"])
            for c in ("folgaE_mm", "folgaD_mm"):
                try:
                    x = float(L.get(c, "nan"))
                    if x == x: F[ch].append(x)
                except ValueError: pass
            if n in bios:
                e, b = bios[n]
                if e.por(L):
                    f = b.fora(b.medir()); B[ch][0] += 1; B[ch][1] += len(f)
                    for k, v, _ in f: B[ch][2][base(k)] += 1
    todos = [x[0] for v in A.values() for x in v]
    o = ["DESLIZE POR PONTO FIXO DA SOLA, SOLA×CHÃO E BIOMECANICA DOS NPCs — estado do jogo (limitador ligado), locais: " + ", ".join(locais),
         f"apoios medidos: {len(todos)}; deslize mediana {med(todos):.3f} m/s; pior {max(todos) if todos else float('nan'):.3f} m/s; NPCs×clipe com mediana > 0,10 m/s: {sum(1 for v in A.values() if med([x[0] for x in v]) > 0.10)} de {len(A)}",
         f"Biomecanica: quadros {sum(v[0] for v in B.values())}; fora {sum(v[1] for v in B.values())}",
         "Deslize = deslocamento horizontal do MESMO vértice da sola enquanto ele fica a ≤ 15 mm do chão ÷ duração (jb_npcs.cs). O que vale é o do TRECHO CENTRAL (20–80 % da duração; apoios de 0,10 s ou mais): o começo pega a chegada do pé e o fim o despregue.",
         "PLATÔ = maior trecho seguido do apoio com o vértice a ≤ 8 mm do chão e |vy| < 0,05 m/s (3 amostras ou mais): é o critério que vale. Alvo ABSOLUTO ≤ 0,10 m/s.",
         "CALIBRAÇÃO: a linha JOGADOR é o jogador medido com o MESMO medidor (andar aprovado pelo dono). Alvo dos NPCs: igual ao jogador ± 0,05 m/s e ≤ 0,10 m/s.", "",
         "NPC | clipe real | apoios | deslize no PLATÔ mediana / pior (nº; duração; pé ÷ corpo: + = clipe lento para o corpo, − = rápido) — do trecho CENTRAL do apoio mediana / pior (nº) — do apoio inteiro mediana / pior (m/s) | apoio mediano (s; mm) | corpo (m/s) | sola×chão mín…máx (mm; <0 = dentro do chão) | Biomecanica quadros/fora"]
    for ch in sorted(set(A) | set(B), key=lambda k: (k[1], k[0])):
        a = A.get(ch, []); f = F.get(ch, []); b = B.get(ch)
        if not a and (not b or b[0] < 20): continue
        ds = [x[0] for x in a]; dc = [x[4] for x in a if x[4] == x[4]]; dp = [x[5] for x in a if x[5] == x[5]]; rz = [x[6] for x in a if x[6] == x[6]]; pz = [x[7] for x in a if x[7] == x[7]]
        o.append(f"{ch[0]} | {ch[1]} | {len(a)} | " + (f"PLATÔ {(med(dp) if dp else float('nan')):.3f} / {(max(dp) if dp else float('nan')):.3f} m/s ({len(dp)} platôs de {(med(pz) if pz else float('nan')):.2f} s; pé levado ÷ corpo {(100 * med(rz) if rz else float('nan')):+.0f} %) — CENTRAL {(med(dc) if dc else float('nan')):.3f} / {(max(dc) if dc else float('nan')):.3f} ({len(dc)}) — inteiro {med(ds):.3f} / {max(ds):.3f} | {med([x[1] for x in a]):.2f} s; {med([x[2] for x in a]):.0f} mm | {med([x[3] for x in a]):.2f}" if a else "— | — | —")
                 + " | " + (f"{min(f):+.0f}…{max(f):+.0f}" if f else "—") + " | " + (f"{b[0]}/{b[1]}" + (f" {dict(b[2].most_common(4))}" if b[1] else "") if b else "—")
                 + ("   <- ACIMA DE 0,10 (platô)" if dp and med(dp) > 0.10 else "   <- sem platô: ver o central" if not dp and dc and med(dc) > 0.10 else ""))
    o += ["", f"apoios DESCARTADOS por terem a pose nova em menos de 95 % dos quadros (NPC fora do quadro ou no LOD manual): {DESC[0]}"]
    o += ["", "FPS e LOD por janela (do medidor):"] + ["   " + x for x in FIMS]
    open(saida, "w", encoding="utf-8").write("\n".join(o) + "\n"); print("\n".join(o))


main()
