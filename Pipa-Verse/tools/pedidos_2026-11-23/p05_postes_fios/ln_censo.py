# P05_LN: censo pelo disco (cenas de setor) só das 3 pontas da Laje Nova que passavam de 5 cm. Uso: python ln_censo.py <rótulo>
import guarda_pesado   # 26/11: não roda com trava/Unity de outro (regra do coordenador)
import io, contextlib, sys, numpy as np
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
subprocess = __import__("subprocess"); subprocess.run([sys.executable, "cena_setores.py"], check=True, capture_output=True)   # lê as cenas de agora
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
res, cabos = ns["antes_real"], ns["cabos"]
lin = [f"{sys.argv[1] if len(sys.argv) > 1 else 'agora'}:"]
for r in res:
    c = cabos[r["ci"]]
    if c["nome"] in ("Fios_LN_033_040", "Fios_LN_025_026") and c["cena"].startswith("Perto"):
        lin.append(f"  {c['nome']} ({c['cena']}) ponta s={r['s']:.0f} × {str(r['poste']).split('@')[0]}: {r['d'] * 100:.1f} cm")
ln = [r["d"] for r in res if "LN" in cabos[r["ci"]]["rf"]]
lin.append(f"  LN inteira: {len(ln)} pontas, acima de 5 cm: {sum(d > 0.05 for d in ln)}, máx {max(ln) * 100:.1f} cm")
open("medidas/ln_censo.txt", "a", encoding="utf-8").write("\n".join(lin) + "\n"); print("\n".join(lin))
