import bpy, sys
from mathutils import Vector
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova")
import ln_ruas, importlib; importlib.reload(ln_ruas)
ls = ln_ruas.todas_linhas(); pr = ls["Rampa_S"][0]; rm = ls["Rua_Media"][0]
print("fim rampa", [round(v,2) for v in pr[-1]], "ini rua media", [round(v,2) for v in rm[0]])
dg = bpy.context.evaluated_depsgraph_get()
for p in pr[-20::3] + [pr[-1]]:
    ok, loc, n, i, ob, mw = bpy.context.scene.ray_cast(dg, Vector((p[0], p[1], 30)), Vector((0, 0, -1)))
    print([round(v,1) for v in p], ob.name if ok else None, round(loc.z,2) if ok else None)
