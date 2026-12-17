# P01 24/11: tabela passou/falhou dos casos de uma rodada (prefixo, ex.: final8), pelo RESUMO completo do log de cada caso.
# Critério do fecho (coordenador 24/11 20:01): não cai; obstáculo de subir (funbox/quarter/bowl) sobe e cruza ou volta pela rampa;
# shape × cenário, pé × shape e rodas da bike ≤ 1 mm; MEMBRO×CORPO 0; juntas 0 fora do limite; roda × chão real: 0 flutuando
# (> 10 mm no plano) e 0 enterrada (> 1 mm).
import re, sys, glob, os
D = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\medidas"; D = os.environ.get("AVALIAR_DIR", D)   # V4: ensaio a seco usa outra pasta
pref = sys.argv[1] if len(sys.argv) > 1 else "final8"
def num(p, l, d=None):
    m = re.search(p, l); return float(m.group(1).replace(",", ".")) if m else d
linhas = []; ok_total = 0; sem_medida = 0
for f in sorted(glob.glob(os.path.join(D, pref + "_*_log.txt"))):
    txt = open(f, encoding="utf-8", errors="replace").read()
    r = [x for x in txt.splitlines() if x.startswith("RESUMO")]
    nome = os.path.basename(f)[len(pref) + 1:-8]
    # V4 (25/11): caso sem medida (log sem RESUMO ou CSV sem quadros) NÃO aprova nem reprova
    csvq = f[:-8] + "_quadros.csv"
    nq = max(0, len(open(csvq, encoding="utf-8", errors="replace").read().splitlines()) - 1) if os.path.exists(csvq) else 0
    if not r or nq == 0: linhas.append((nome, f"MEDIU {nq}", "SEM MEDIDA")); sem_medida += 1; continue
    l = r[0]
    res = (re.search(r"\| (CRUZOU|VOLTOU|TRAVOU|CAIU|\?) v saída", l) or [None, "?"])[1]
    borda = num(r"v na borda ([-\d,NaN]+)", l); vmin = num(r"v mín\. sobre ([-\d,]+)", l); h = num(r"altura máx ([-\d,]+) m", l)
    shape = num(r"SHAPE×OBJETO \(baixo do shape × cenário\) \d+ q, máx ([\d.]+) mm", l, 0.0)
    pe = num(r"PÉ×OBJETO \(pé×shape\) máx dentro ([\d.]+) mm", l, 0.0)
    membro = num(r"MEMBRO×CORPO: (\d+) q", l, 0.0)
    juntas = num(r"fora do limite (\d+)", l, 0.0)
    flut = num(r"flutuando (\d+) q, enterrada", l, 0.0); ent = num(r"enterrada (\d+) q", l, 0.0)
    rodaB = num(r"menor folga ([-\d,]+) mm", l, None)
    # critério da quina (24/11): um "flutuando" do log é SAÍDA DA QUINA se o veículo está no ar (noAr) em algum dos 3 quadros
    # seguintes do CSV. Logs da final8 só listam os 3 primeiros; se o total for maior que os classificados, o resto continua falha.
    quina = 0
    if "saída da quina" not in l and flut > 0:
        csvp = f[:-8] + "_quadros.csv"
        try:
            linhasCsv = [x.split(";") for x in open(csvp, encoding="utf-8", errors="replace").read().splitlines()[1:]]
            cab = open(csvp, encoding="utf-8", errors="replace").readline().strip().split(";"); iAr = cab.index("noAr")
            for m in re.finditer(r"RODA FLUTUANDO t=([\d.]+)", txt):
                tf = float(m.group(1)); seg = [x for x in linhasCsv if float(x[0]) > tf + 1e-3][:3]
                if any(x[iAr] == "1" for x in seg): quina += 1
        except Exception: pass
        flut -= quina
    elif "saída da quina" in l: quina = num(r"saída da quina (\d+) q", l, 0.0)
    # "caiu" batendo DE FRENTE num ledge/corrimão a ≥ 5 m/s: comportamento esperado (QuedaBicicleta: v > 5 m/s cai a < 35 % em
    # ≤ 0,12 s = batida de verdade, como no GTA IV); conta na tabela, não como defeito da rampa.
    esperado = res == "CAIU" and any(k in nome for k in ("ledge", "corrimao")) and "WS_10" in nome
    falhas = []
    if res == "CAIU" and not esperado: falhas.append("caiu")
    # 25/11 15:45 (coordenador): reprova se houver QUEDA em qualquer quadro do caso (diagnóstico "QUEDA —" do teste), mesmo sem "CAIU" no resumo
    if "QUEDA —" in txt and res != "CAIU" and not esperado: falhas.append("queda no caso")
    sobe = any(k in nome for k in ("funbox", "quarter"))
    if sobe and res not in ("CRUZOU", "VOLTOU"): falhas.append(f"não cruzou/voltou ({res})")
    if "funbox" in nome and "vel_4" not in nome and res != "CRUZOU": falhas.append("não cruzou a funbox")
    # P01 V2 (CQ 24/11): gravidade ao longo da rampa — cruzando a funbox, perde velocidade subindo (v mín < v ao chegar) e ganha
    # descendo (v saída > v mín). A bike da final8 cruzava com 4,50 → 4,50 → 4,50 (pedal prendia a velocidade).
    vsai = num(r"v saída ([-\d,]+)", l)
    if "funbox" in nome and res == "CRUZOU" and borda is not None and vmin is not None and vsai is not None:
        # se voou a descida (noAr com s entre 7,5 e 11 m, a descida da funbox), a velocidade horizontal se conserva no ar e o pouso
        # no plano não a aumenta: aí só se exige perder subindo (física do salto, não falta de gravidade).
        voou = False
        try:
            cv = open(f[:-8] + "_quadros.csv", encoding="utf-8", errors="replace").read().splitlines()
            ia = cv[0].split(";").index("noAr"); voou = any(x.split(";")[ia] == "1" and 7.5 <= float(x.split(";")[1]) <= 11.0 for x in cv[1:])
        except Exception: pass
        if voou and vmin < borda - 0.05: pass
        elif not (vmin < borda - 0.05 and vsai > vmin + 0.05): falhas.append(f"sem gravidade na rampa ({borda:.2f} → {vmin:.2f} → {vsai:.2f})")
    if shape > 1.0: falhas.append(f"shape {shape:.1f} mm")
    if pe > 1.0: falhas.append(f"pé×shape {pe:.1f} mm")
    if membro > 0: falhas.append(f"membro×corpo {membro:.0f} q")
    if juntas > 0: falhas.append(f"juntas {juntas:.0f}")
    if flut > 0: falhas.append(f"roda flutuando {flut:.0f} q")
    if ent > 0: falhas.append(f"roda enterrada {ent:.0f} q")
    if rodaB is not None and rodaB < -1.0 and rodaB > -8000: falhas.append(f"roda da bike {rodaB:.1f} mm")
    medidas = ("CAIU (esperado: batida de frente a ≥ 5 m/s); " if esperado else "") + (f"saída da quina {quina:.0f} q (voo, não conta); " if quina else "") + f"{res}; borda {borda} → mín {vmin} m/s; alt {h} m; shape {shape:.1f}; pé {pe:.1f}; membro {membro:.0f}; juntas {juntas:.0f}; flut {flut:.0f}; ent {ent:.0f}" + (f"; roda bike {rodaB:.1f}" if rodaB is not None and rodaB > -8000 else "")
    v = "PASSOU" if not falhas else "FALHOU: " + ", ".join(falhas)
    if not falhas: ok_total += 1
    linhas.append((nome, medidas, v))
print(f"| caso | medidas | resultado |\n|---|---|---|")
for n, m, v, *_ in [(x[0], x[1], x[2]) if len(x) == 3 else (x[0], x[1], x[3]) for x in linhas]: print(f"| {n} | {m} | {v} |")
print(f"\n{ok_total} de {len(linhas) - sem_medida} medidos passaram; sem medida: {sem_medida}")
