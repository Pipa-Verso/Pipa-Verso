# Uso: copiar para r_*.py trocando ETAPAS_RODAR; manda pela fila (ln.sh).
import sys, importlib, time, bpy
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
ETAPAS_RODAR = ["predios", "guardas", "postes", "vegetacao", "vasos"]
import ln_planta; importlib.reload(ln_planta)
import ln_geo; importlib.reload(ln_geo)
import ln_base; importlib.reload(ln_base)
import ln_ruas; importlib.reload(ln_ruas)
mods = [ln_base, ln_ruas]
try:
    import ln_predios; importlib.reload(ln_predios); mods.append(ln_predios)
except ImportError: pass
try:
    import ln_detalhes; importlib.reload(ln_detalhes); mods.append(ln_detalhes)
except ImportError: pass
for e in ETAPAS_RODAR:
    t = time.time()
    for m in mods:
        if e in getattr(m, "ETAPAS", {}):
            m.ETAPAS[e](); break
    print(f"etapa {e}: {time.time()-t:.1f}s")

SALVAR = True
if SALVAR:
    bpy.ops.wm.save_mainfile(); print("salvo")
