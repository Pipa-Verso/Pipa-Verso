# -*- coding: utf-8 -*-
"""P04 TORNOZELO_JOGADOR: juiz do tornozelo do jogador (medidas/tzj_<tag>.csv do p04_tz_jogador.cs "medir").
Imprime "MEDIU n quadros" (pés × quadros) e, por clipe e pé, a faixa do tornozelo antes e depois.
  modo "antes": DENTRO se 100 % dos quadros em −35…+20° (o item fecha como "medido, dentro" e nada é aplicado); FORA diz quantos e o pior.
  modo "depois": PASSA se 100 % dentro, joelho e quadril iguais ao antes (±1°) e o fundo do calçado não desce mais que 8 mm (o pé não entra no chão).
  "pior <tag>": imprime "clipe t" do quadro com o tornozelo mais fora (para a foto). Aborta com motivo sem CSV ou com 0 quadros.
Uso: python -I julga_tzj.py antes|depois|pior <tag>"""
import sys, os, csv, collections
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
modo, tag = sys.argv[1], sys.argv[2]
p = os.path.join(os.environ.get("P04_MEDIDAS", os.path.join(AQUI, "..", "medidas")), f"tzj_{tag}.csv")
if not os.path.exists(p): print(f"ABORTA: tzj_{tag}.csv não existe"); sys.exit(2)
rows = [r for r in csv.DictReader(open(p, encoding="utf-8"), delimiter=";") if r["tz_antes"] not in ("NaN", "")]
f = lambda r, k: float(r[k])
if modo == "pior":
    r = max(rows, key=lambda r: max(f(r, "tz_antes") - 20, -35 - f(r, "tz_antes"))); print(r["clipe"], r["t"]); sys.exit(0)
print(f"MEDIU {len(rows)} quadros (pés × quadros)")
if not rows: print("ABORTA: 0 quadros"); sys.exit(3)
g = collections.defaultdict(list)
for r in rows: g[(r["clipe"], r["pe"])].append(r)
fora_a = fora_d = mudou = desce = 0
for (c, pe), rs in sorted(g.items()):
    ta = [f(r, "tz_antes") for r in rs]; td = [f(r, "tz_depois") for r in rs]
    na = sum(1 for x in ta if x > 20 or x < -35); nd = sum(1 for x in td if x > 20 or x < -35)
    dj = max(abs(f(r, "joelho_depois") - f(r, "joelho_antes")) for r in rs); dq = max(abs(f(r, "quadril_depois") - f(r, "quadril_antes")) for r in rs)
    dfundo = min(f(r, "fundo_depois") - f(r, "fundo_antes") for r in rs)
    fora_a += na; fora_d += nd; mudou += (dj > 1 or dq > 1); desce += dfundo < -0.008
    print(f"{c:12s} pé {pe}: antes {min(ta):+.0f}…{max(ta):+.0f}° ({na}/{len(rs)} fora) | depois {min(td):+.0f}…{max(td):+.0f}° ({nd} fora) | joelho Δ{dj:.1f}° quadril Δ{dq:.1f}° | fundo do calçado {dfundo*1000:+.0f} mm")
if modo == "antes":
    print("VEREDITO: DENTRO DA LEI — medido, dentro; nada a aplicar" if fora_a == 0 else f"VEREDITO: FORA DA LEI em {fora_a} quadros — aplicar a limitação"); sys.exit(0 if fora_a == 0 else 1)
ok = fora_d == 0 and mudou == 0 and desce == 0
print(f"VEREDITO: {'PASSA' if ok else 'FALHA'} (fora depois {fora_d}, outros ossos mudaram em {mudou}, pé desceu > 8 mm em {desce})"); sys.exit(0 if ok else 1)
