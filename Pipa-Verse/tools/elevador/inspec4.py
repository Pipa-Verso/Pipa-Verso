import bpy, mathutils, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
m = bpy.data.materials["Material.011"]
for n in m.node_tree.nodes:
    print("no", n.type, n.name, getattr(getattr(n, "image", None), "filepath", ""), getattr(getattr(n, "image", None), "size", ""))
balc = bpy.data.objects["root"]
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
ms = [o for o in desc(balc) if o.type == 'MESH']
bb = [o.matrix_world @ mathutils.Vector(c) for o in ms for c in o.bound_box]
print("balcao caixa", [round(min(v[i] for v in bb), 2) for i in range(3)], [round(max(v[i] for v in bb), 2) for i in range(3)])
print("balcao materiais", {mm.name for o in ms for mm in o.data.materials if mm})
for mm in {mm for o in ms for mm in o.data.materials if mm}:
    for n in mm.node_tree.nodes:
        if n.type == 'TEX_IMAGE': print("  img", n.image.filepath if n.image else None, n.image.size[:] if n.image else None)
c = [(min(v[i] for v in bb) + max(v[i] for v in bb)) / 2 for i in range(3)]
foto_lib.foto("a2_balcao", tuple(c), 3.5, 200, 20)
foto_lib.foto("a2b_balcao_tras", tuple(c), 3.5, 20, 20)
