# P01 — FECHAMENTO do pedido 1 ("o skate não sobe a rampinha"), escrito a partir das medidas da rodada (prefixo, padrão p01s).
# Para cada caso: rampa, sentido, como foi (remando W / rolando sem remar vel), velocidade ao chegar → mínima, altura alcançada × altura da
# rampa, resultado (CRUZOU / VOLTOU / TRAVOU / CAIU), contato (pé × shape, shape × objeto, rodas, juntas — pelo avaliar.py) e a foto.
# Uso: python fechamento_pedido1.py [prefixo] [arquivo_saida.md]   (AVALIAR_DIR = pasta das medidas, para o ensaio a seco)
import re, os, sys, glob, subprocess
D = os.environ.get("AVALIAR_DIR", r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\medidas")
pre = sys.argv[1] if len(sys.argv) > 1 else "p01s"
saida = sys.argv[2] if len(sys.argv) > 2 else None
ALT = {"funbox": 0.80, "quarter_leste": 1.60, "quarter_sul": 1.60, "bowl": 2.10}
NOME = {"funbox": "funbox (rampinha 0,8 m)", "quarter_leste": "quarter pipe leste (1,6 m)", "quarter_sul": "quarter pipe sul (1,6 m)", "bowl": "bowl (2,1 m de fundo)"}
def num(p, l):
    m = re.search(p, l); return float(m.group(1).replace(",", ".")) if m and m.group(1) not in ("NaN",) else None
tab = subprocess.run([sys.executable, os.path.join(os.path.dirname(__file__), "avaliar.py"), pre], capture_output=True, text=True, encoding="utf-8", env=dict(os.environ, PYTHONIOENCODING="utf-8")).stdout
linhas = []
for f in sorted(glob.glob(os.path.join(D, pre + "_skate_*_log.txt"))):
    caso = os.path.basename(f)[len(pre) + 1:-8]
    l = next((x for x in open(f, encoding="utf-8", errors="replace") if x.startswith("RESUMO")), "")
    obst = next((k for k in ("quarter_leste", "quarter_sul", "funbox", "bowl") if k in caso), "?")
    modo = "remando (W)" if "_W_" in caso else "remando forte (W+Shift)" if "_WS_" in caso else "rolando sem remar" if "_vel" in caso else "?"
    sent = "+x" if "_xp_" in caso else "−x" if "_xn_" in caso else "−z" if "_zn_" in caso else "+z"
    res = (re.search(r"\| (CRUZOU|VOLTOU|TRAVOU|CAIU|\?) v saída", l) or [None, "?"])[1]
    vb = num(r"v na borda ([-\d,NaN]+)", l); vm = num(r"v mín\. sobre ([-\d,]+)", l); h = num(r"altura máx ([-\d,]+) m", l)
    jul = re.search(r"\| " + re.escape(caso) + r" \|[^\n]*\| ([^|]*) \|", tab); jul = jul.group(1).strip() if jul else "?"
    if obst == "bowl": sobe = "atravessou o bowl" if res == "CRUZOU" else "não atravessou (" + res + ")"
    elif obst == "funbox": sobe = "SOBE e passa por cima" if res == "CRUZOU" else ("sobe até " + (f"{h:.2f}" if h is not None else "?") + " m e volta" if res == "VOLTOU" else "NÃO sobe (" + res + ")")
    else: sobe = ("SOBE até " + (f"{h:.2f}" if h is not None else "?") + f" m de {ALT[obst]:.1f} e volta pela rampa") if res in ("VOLTOU", "CRUZOU") else "NÃO sobe (" + res + ")"
    linhas.append((NOME.get(obst, obst), sent, modo, vb, vm, h, res, sobe, jul, caso))
out = ["| rampa | sentido | como | v ao chegar → mín (m/s) | altura alcançada | resultado | o skate sobe? | contato (pé×shape, shape, rodas, juntas) | caso |", "|---|---|---|---|---|---|---|---|---|"]
for r in linhas:
    out.append(f"| {r[0]} | {r[1]} | {r[2]} | {r[3] if r[3] is not None else '—'} → {r[4] if r[4] is not None else '—'} | {r[5] if r[5] is not None else '—'} m | {r[6]} | **{r[7]}** | {r[8]} | `{r[9]}` |")
texto = "\n".join(out)
print(texto)
if saida: open(saida, "w", encoding="utf-8").write(texto + "\n")
