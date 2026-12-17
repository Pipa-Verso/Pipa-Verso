# 25/11/2026 (P04 SOLA): juiz do pé de APOIO. Uso: python -I julga_sola_apoio.py <tag> [<tag2> ...]
# Lê medidas/sola_apoio_<tag>_quadros.csv (p04_sola_apoio.cs) e grava medidas/sola_apoio_<tag>.csv (uma linha por NPC).
# Apoio: no quadro, o pé de MENOR folga, se a velocidade horizontal dele < 0,15 m/s. Parado (corpo < 0,10 m/s e os dois pés < 0,15 m/s):
# julga o pé que carrega o peso (o mais baixo) e, do outro, só a penetração. Régua da LEI (CLAUDE.md, item 5): -1 ... +8 mm no apoio.
# 26/11/2026 (pelada com a partida começada: o juiz contava passada/salto do clipe como apoio): um quadro com os DOIS pés a mais de AR_MM
# do chão é "no ar" e NÃO é apoio. Para isso não esconder quem flutua, o tempo SEGUIDO no ar é medido: AR_MAX_S ou mais = FORA (flutuando).
import csv, collections, statistics, sys, os

M = os.path.join(os.path.dirname(os.path.abspath(__file__)), "medidas")
V_PE, V_CORPO, MIN_MM, MAX_MM = 0.15, 0.10, -1.0, 8.0
AR_MM, AR_MAX_S, V_CORRIDA = 30.0, 0.5, 3.0   # no ar seguido só conta para "flutuando" com o corpo abaixo de V_CORRIDA m/s


def julgar(tag):
    quadros = collections.defaultdict(lambda: collections.defaultdict(dict))
    with open(os.path.join(M, f"sola_apoio_{tag}_quadros.csv"), encoding="utf-8") as f:
        for r in csv.DictReader(f, delimiter=";"):
            quadros[r["nome"]][int(r["quadro"])][r["pe"]] = r
    linhas, dentro, fora = [], 0, 0
    for nome, qs in sorted(quadros.items()):
        apoio = []  # (folga_mm, linha, parado)
        outro = []  # parado: o pé que NÃO carrega o peso (só a penetração é julgada; a altura fica registrada)
        n_ar, ar_max, ar_ini, t_ant = 0, 0.0, None, None
        for q in sorted(qs):
            pes = qs[q]
            if len(pes) < 2:
                continue
            e, d = pes["E"], pes["D"]
            t = float(e["t"])
            if t_ant is not None and t - t_ant > 0.5:   # buraco na amostra (clipe sentado/escada pulado): a sequência no ar recomeça
                ar_ini = None
            t_ant = t
            fe, fd = float(e["folga"]) * 1000, float(d["folga"]) * 1000
            if min(fe, fd) > AR_MM:   # os dois pés no ar: passada, salto — ou flutuando, se durar
                n_ar += 1
                if float(e["v_corpo"]) >= V_CORRIDA:   # correndo: é a fase de voo da passada (o t do csv é tempo real; com o medidor o jogo anda devagar)
                    ar_ini = None
                    continue
                if ar_ini is None:
                    ar_ini = t
                ar_max = max(ar_max, t - ar_ini)
                continue
            ar_ini = None
            ve, vd, vc = float(e["v_pe"]), float(d["v_pe"]), float(e["v_corpo"])
            if vc < V_CORPO and ve < V_PE and vd < V_PE:
                m, o = (e, d) if fe <= fd else (d, e)
                apoio.append((float(m["folga"]) * 1000, m, True)); outro.append(float(o["folga"]) * 1000)
            else:
                m = e if fe <= fd else d
                if float(m["v_pe"]) < V_PE:
                    apoio.append((float(m["folga"]) * 1000, m, False))
        total = len(qs)
        flutua = ar_max >= AR_MAX_S
        if not apoio:
            v = "FORA" if flutua else "SEM APOIO"
            fora += flutua
            linhas.append([nome, total, 0, "", "", "", "", "", "", "", "", "", "", "", n_ar, f"{ar_max:.2f}", v])
            continue
        fs = [a[0] for a in apoio]
        mn, mx, med = min(fs), max(fs), statistics.median(fs)
        pior = min(apoio, key=lambda a: a[0]) if -mn > mx - MAX_MM else max(apoio, key=lambda a: a[0])
        chao = collections.Counter(a[1]["chao"] for a in apoio).most_common(1)[0][0]
        clipe = collections.Counter(a[1]["clipe"] for a in apoio).most_common(1)[0][0]
        parado = sum(1 for a in apoio if a[2]) * 100 // len(apoio)
        n_fora = sum(1 for x in fs if x < MIN_MM or x > MAX_MM) + sum(1 for x in outro if x < MIN_MM)
        ok = n_fora == 0 and not flutua
        o_min = f"{min(outro):.1f}" if outro else ""
        o_max = f"{max(outro):.1f}" if outro else ""
        dentro += ok
        fora += not ok
        p = pior[1]
        linhas.append([nome, total, len(apoio), f"{mn:.1f}", f"{mx:.1f}", f"{med:.1f}", n_fora, chao, clipe, parado,
                       f"{p['clipe']}/{p['pe']}/{p['parte']}/incl{p['incl_pe']}/corr{float(p['corr_malha'])*1000 if p['corr_malha'] != '-' else 0:.0f}mm/chao_var{float(p['chao_var'])*1000:.0f}mm/{p['chao']}",
                       p["dist"], o_min, o_max, n_ar, f"{ar_max:.2f}", "dentro" if ok else "FORA"])
    saida = os.path.join(M, f"sola_apoio_{tag}.csv")
    with open(saida, "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(["nome", "quadros", "quadros_apoio", "apoio_min_mm", "apoio_max_mm", "apoio_mediana_mm", "quadros_fora", "chao", "clipe", "parado_%", "pior_quadro", "dist_m", "outro_pe_min_mm", "outro_pe_max_mm", "quadros_no_ar", "no_ar_seguido_s", "veredito"])
        w.writerows(linhas)
    sem = sum(1 for l in linhas if l[-1] == "SEM APOIO")
    print(f"MEDIU {tag}: {len(linhas)} NPCs | dentro {dentro} | FORA {fora} | sem quadro de apoio {sem} | {saida}")
    for l in linhas:
        if l[-1] != "dentro":
            print("  ", " | ".join(str(x) for x in l))
    return linhas


if __name__ == "__main__":
    for t in sys.argv[1:]:
        julgar(t)
