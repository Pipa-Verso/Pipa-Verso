import bpy, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/fachadas")
import fachadas_lib as L
for n in ("Predios_Escada", "Predios_Remendos"):
    c = bpy.data.collections.get(n)
    if c: L.limpar_colecao(c); bpy.data.collections.remove(c)
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_mainfile(); print("ok", len(bpy.data.objects))
