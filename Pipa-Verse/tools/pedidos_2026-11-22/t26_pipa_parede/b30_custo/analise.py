# -*- coding: utf-8 -*-
# T26 b30 — ANÁLISE do csv por quadro da medida de 25/11 06:42 (b25_fita/t26_molduras_custo.cs): de onde vem o ruído e o que a
# medida permite afirmar. Só LÊ rodada_b25_resultados/molduras_custo_quadros.csv; imprime e grava b30_custo/analise_numeros.txt.
#   python analise.py [csv]
# Sem numpy (python puro); bootstrap com semente fixa (resultado repetível).
import io, os, sys, random, statistics as st
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass

AQUI = os.path.dirname(os.path.abspath(__file__))
CSV = sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "..", "..", "rodada_b25_resultados", "molduras_custo_quadros.csv")
FIXO_MS = 1000.0 / 60.0      # fixedDeltaTime 0,017 s (molduras_custo.txt)
N_BOOT, BLOCO, SEMENTE = 4000, 10, 2611
FASES = ["A1", "B1", "A2", "B2"]
COL = {"quadro": 3, "simulate": 4, "fixed": 7, "raio": 8, "esfera": 9, "consultas": 10}
SAI = []


def L(s=""):
    print(s); SAI.append(s)


def n3(v): return ("%.3f" % v).replace(".", ",")


def ler():
    d = {f: {k: [] for k in COL} for f in FASES}; quadros = {f: [] for f in FASES}
    with io.open(CSV, encoding="utf-8") as f:
        next(f)
        for l in f:
            p = l.strip().split(";")
            if len(p) < 11 or p[0] not in d: continue
            quadros[p[0]].append(int(p[2]))
            for k, c in COL.items(): d[p[0]][k].append(float(p[c]))
    return d, quadros


def p95(v):
    o = sorted(v); return o[min(len(o) - 1, max(0, int(0.95 * len(o) + 0.999999) - 1))]


def corr(a, b):
    n = min(len(a), len(b)); a, b = a[:n], b[:n]; ma, mb = st.mean(a), st.mean(b)
    sa = sum((x - ma) ** 2 for x in a) ** 0.5; sb = sum((y - mb) ** 2 for y in b) ** 0.5
    return sum((x - ma) * (y - mb) for x, y in zip(a, b)) / (sa * sb) if sa > 0 and sb > 0 else 0.0


def reamostra(v, rnd):
    """bootstrap por BLOCOS de quadros seguidos (os quadros vizinhos não são independentes)."""
    n = len(v); o = []
    while len(o) < n:
        i = rnd.randrange(0, n); o.extend(v[i:i + BLOCO])
    return o[:n]


def boot(com, sem, est, rnd):
    """IC 95 % de est(COM) − est(SEM); com/sem = listas de fases (reamostra dentro de cada fase e junta)."""
    ds = []
    for _ in range(N_BOOT):
        a = []; b = []
        for v in com: a.extend(reamostra(v, rnd))
        for v in sem: b.extend(reamostra(v, rnd))
        ds.append(est(a) - est(b))
    ds.sort(); return ds[int(0.025 * N_BOOT)], ds[int(0.975 * N_BOOT) - 1]


def por_passo(fx, dt):
    """ms de física por PASSO FIXO: soma da física / (tempo da fase / 16,67 ms). Quadro > 333 ms conta como 333 (maximumDeltaTime padrão)."""
    passos = sum(min(x, 333.0) for x in dt) / FIXO_MS
    return sum(fx) / passos if passos > 0 else 0.0


def main():
    d, quadros = ler(); rnd = random.Random(SEMENTE)
    L("T26 b30 — análise de %s" % os.path.normpath(CSV))
    L("quadros por fase: " + "; ".join("%s %d (nº %d a %d)" % (f, len(d[f]["quadro"]), quadros[f][0], quadros[f][-1]) for f in FASES))
    L("")
    L("1) POR FASE (ms por quadro): média | mediana | p95 | pior")
    for k in ("quadro", "fixed", "simulate", "consultas"):
        for f in FASES:
            v = d[f][k]; L("  %-9s %s: %s | %s | %s | %s" % (k, f, n3(st.mean(v)), n3(st.median(v)), n3(p95(v)), n3(max(v))))
    L("")
    L("2) PICOS ISOLADOS (quadro > 3x a mediana da fase): quantos, e a média do quadro e da física (fixed) sem eles")
    for f in FASES:
        q = d[f]["quadro"]; fx = d[f]["fixed"]; m = st.median(q); pic = [i for i, x in enumerate(q) if x > 3 * m]
        sq = [x for i, x in enumerate(q) if i not in pic]; sf = [x for i, x in enumerate(fx) if i not in pic]
        L("  %s: %d picos (%s) | quadro: média %s -> sem picos %s | fixed: média %s -> sem picos %s" % (
            f, len(pic), ", ".join("%.0f ms no %dº" % (q[i], i + 1) for i in pic[:5]), n3(st.mean(q)), n3(st.mean(sq)), n3(st.mean(fx)), n3(st.mean(sf))))
    L("")
    L("3) A FÍSICA POR QUADRO ACOMPANHA O TAMANHO DO QUADRO? (o jogo roda a ~%s ms/quadro = ~%s passos fixos de 16,67 ms por quadro)" % (
        n3(st.mean(sum((d[f]["quadro"] for f in FASES), []))), n3(st.mean(sum((d[f]["quadro"] for f in FASES), [])) / FIXO_MS)))
    for f in FASES:
        q = d[f]["quadro"]; fx = d[f]["fixed"]
        L("  %s: correlação fixed x quadro (mesmo quadro) %s; com o quadro anterior %s; com o seguinte %s | passos/quadro %s | fixed por PASSO %s ms" % (
            f, n3(corr(fx, q)), n3(corr(fx[1:], q[:-1])), n3(corr(fx[:-1], q[1:])), n3(st.mean([min(x, 333.0) for x in q]) / FIXO_MS), n3(por_passo(fx, q))))
    z = [x for f in FASES for x in d[f]["fixed"]]
    L("  quadros com fixed = 0 (nenhum passo fixo no quadro): %d de %d; valores de fixed agrupados em múltiplos do passo: mediana %s, quartis %s / %s" % (
        sum(1 for x in z if x == 0.0), len(z), n3(st.median(z)), n3(sorted(z)[len(z) // 4]), n3(sorted(z)[3 * len(z) // 4])))
    L("")
    L("4) INÍCIO DE FASE x RESTO (fase 'quente' ou esquentando?): mediana dos 20 primeiros quadros x dos demais; e 1ª metade x 2ª metade")
    for k in ("quadro", "fixed", "consultas"):
        for f in FASES:
            v = d[f][k]; h = len(v) // 2
            L("  %-9s %s: 20 primeiros %s x resto %s | 1ª metade %s x 2ª metade %s" % (k, f, n3(st.median(v[:20])), n3(st.median(v[20:])), n3(st.median(v[:h])), n3(st.median(v[h:]))))
    L("")
    L("5) DERIVA NO TEMPO (cenas carregadas: A1 30, B1 30, A2 32, B2 33): mesma condição, repetição 2 − repetição 1")
    for k in ("quadro", "fixed", "simulate", "consultas"):
        L("  %-9s COM A2−A1: média %s, mediana %s | SEM B2−B1: média %s, mediana %s" % (
            k, n3(st.mean(d["A2"][k]) - st.mean(d["A1"][k])), n3(st.median(d["A2"][k]) - st.median(d["A1"][k])),
            n3(st.mean(d["B2"][k]) - st.mean(d["B1"][k])), n3(st.median(d["B2"][k]) - st.median(d["B1"][k]))))
    L("  fixed por PASSO: A1 %s, B1 %s, A2 %s, B2 %s" % tuple(n3(por_passo(d[f]["fixed"], d[f]["quadro"])) for f in FASES))
    L("")
    L("6) DIFERENÇA COM − SEM, por par e junta; IC 95 %% por bootstrap de blocos de %d quadros (%d reamostras, semente %d)" % (BLOCO, N_BOOT, SEMENTE))
    pares = [("A1−B1 (30 x 30 cenas: o único par com as MESMAS cenas)", ["A1"], ["B1"]), ("A2−B1 (vizinhas no tempo, 32 x 30)", ["A2"], ["B1"]),
             ("A2−B2 (32 x 33 cenas)", ["A2"], ["B2"]), ("COM−SEM juntas (a conta do relatório de hoje)", ["A1", "A2"], ["B1", "B2"])]
    guard = {}
    for k in ("fixed", "simulate", "consultas", "quadro"):
        for nome, a, b in pares:
            A = [d[f][k] for f in a]; B = [d[f][k] for f in b]; ja = sum(A, []); jb = sum(B, [])
            lo, hi = boot(A, B, st.mean, rnd); lom, him = boot(A, B, st.median, rnd)
            L("  %-9s %s: média %s [%s; %s] | mediana %s [%s; %s]" % (k, nome, n3(st.mean(ja) - st.mean(jb)), n3(lo), n3(hi), n3(st.median(ja) - st.median(jb)), n3(lom), n3(him)))
            guard[(k, nome[:5])] = (st.mean(ja) - st.mean(jb), lo, hi, st.median(ja) - st.median(jb), lom, him)
    L("  fixed por PASSO (tira o efeito do tamanho do quadro): A1−B1 %s; A2−B1 %s; A2−B2 %s; (A1+A2)−(B1+B2) %s ms por passo" % (
        n3(por_passo(d["A1"]["fixed"], d["A1"]["quadro"]) - por_passo(d["B1"]["fixed"], d["B1"]["quadro"])),
        n3(por_passo(d["A2"]["fixed"], d["A2"]["quadro"]) - por_passo(d["B1"]["fixed"], d["B1"]["quadro"])),
        n3(por_passo(d["A2"]["fixed"], d["A2"]["quadro"]) - por_passo(d["B2"]["fixed"], d["B2"]["quadro"])),
        n3(por_passo(d["A1"]["fixed"] + d["A2"]["fixed"], d["A1"]["quadro"] + d["A2"]["quadro"]) - por_passo(d["B1"]["fixed"] + d["B2"]["fixed"], d["B1"]["quadro"] + d["B2"]["quadro"]))))
    L("")
    L("7) TOTAL (simulação fixed + consultas), por quadro: soma quadro a quadro, mesma conta do item 6")
    tot = {f: [a + b for a, b in zip(d[f]["fixed"], d[f]["consultas"])] for f in FASES}
    for nome, a, b in pares:
        A = [tot[f] for f in a]; B = [tot[f] for f in b]; ja = sum(A, []); jb = sum(B, [])
        lo, hi = boot(A, B, st.mean, rnd); lom, him = boot(A, B, st.median, rnd)
        L("  total     %s: média %s [%s; %s] (meia-largura %s) | mediana %s [%s; %s] (meia-largura %s)" % (
            nome, n3(st.mean(ja) - st.mean(jb)), n3(lo), n3(hi), n3((hi - lo) / 2), n3(st.median(ja) - st.median(jb)), n3(lom), n3(him), n3((him - lom) / 2)))
    io.open(os.path.join(AQUI, "analise_numeros.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")


if __name__ == "__main__":
    main()
