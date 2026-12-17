import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import bmx_pecas as BP; importlib.reload(BP)
for n in ("Seat", "Iron Bar"):
    if "repouso_digo" in BP.PECAS[n]: del BP.PECAS[n]["repouso_digo"]
print("selim desce (bike):", tuple(round(x, 3) for x in BP.selim_desce(0.127)))
BP.colocar(0.0, 0.0); bpy.context.view_layer.update()
o = BP.PECAS["Seat"]; vs = [o.matrix_world @ v.co for v in o.data.vertices]; print("selim z", round(min(v.z for v in vs), 3), "a", round(max(v.z for v in vs), 3), "y", round(min(v.y for v in vs), 3), round(max(v.y for v in vs), 3))
