# P05 (25/11): censo pelo disco contra a CRUZETA REAL da malha de cada poste (não contra o "ponto mais perto da malha acima de 5 m").
# Conta as pontas de fio da REDE que terminam no tronco, mais de 10 cm abaixo da cruzeta de baixo. Ramais de casa ficam fora (chegam à cruzeta
# de cima). Laje Nova é listada à parte: a ponta chega numa peça modelada no corpo do poste (armação da baixa tensão, raio 0,17 m).
# Uso: python iso_censo.py <rótulo>   Saída: medidas/iso_censo.txt (acrescenta)
import guarda_pesado   # 26/11: não roda com trava/Unity de outro (regra do coordenador)
import io, contextlib, sys, subprocess, numpy as np, collections
subprocess.run([sys.executable, "cena_setores.py"], check=True, capture_output=True)
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
postes, res, cabos, familia = ns["postes"], ns["antes_real"], ns["cabos"], ns["familia"]
from cruzeta import cruzeta as _cz
def yc_baixa(v):
    g = _cz(v); return g['yc'] if g else None
cache = {}; fora = collections.Counter(); tot = collections.Counter()
for r in res:
    if r["poste"] is None: continue
    c = cabos[r["ci"]]; fam = familia(c["rf"])
    if fam == "RE" or c["rf"].startswith("Ramal"): continue
    k = r["poste"]; cache.setdefault(k, yc_baixa(postes[k])); yc = cache[k]; tot[fam] += 1
    if yc is not None and r["e"][1] - postes[k]["o"][1] < yc - 0.10: fora[fam] += 1
lin = [f"{sys.argv[1] if len(sys.argv) > 1 else 'agora'}: pontas de fio da rede no TRONCO abaixo da cruzeta — Vila {fora['Vila']} de {tot['Vila']}; LN {fora['LajeNova']} de {tot['LajeNova']} (LN: peça de fixação modelada no corpo)"]
open("medidas/iso_censo.txt", "a", encoding="utf-8").write("\n".join(lin) + "\n"); print("\n".join(lin))
