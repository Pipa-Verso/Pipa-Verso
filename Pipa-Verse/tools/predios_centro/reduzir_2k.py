# [19/10/2026] Disco com ~3 GB livres: reduz as texturas dos prédios baixados do Sketchfab para 2K NO PRÓPRIO ARQUIVO (sem
# backup: o original pode ser baixado de novo pelo uid em br_selecao.json). Usa reduzir() do tools/glb_reduzir_texturas.py.
# Uso: python -I reduzir_2k.py <pasta> [lado]
import os, sys, glob, time
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "glb_reduzir_texturas.py"), encoding="utf8").read()
src = src[:src.rindex("main()")]
ns = {}; exec(compile(src, "glb_reduzir_texturas.py", "exec"), ns)
pasta = sys.argv[1]; lado = int(sys.argv[2]) if len(sys.argv) > 2 else 2048
lixo = os.path.join(os.environ["TEMP"], "glb_lixo_2k")
for p in sorted(glob.glob(os.path.join(pasta, "*.glb"))):
    if time.time() - os.path.getmtime(p) < 20: continue  # ainda chegando
    antes = os.path.getsize(p)
    n, _ = ns["reduzir"](p, lado, pasta, lixo)
    if n:
        bk = os.path.join(lixo, os.path.relpath(p, pasta))
        if os.path.exists(bk): os.remove(bk)
        print(f"{n:3d} imagens  {antes / 2**20:7.1f} -> {os.path.getsize(p) / 2**20:7.1f} MB  {os.path.basename(p)}", flush=True)
