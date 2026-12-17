# Traz as torres do Centro_Reelo.blend (todas menos a T3, que já está aqui) para o Elevadores_Centro.blend, cada uma na
# coleção Torre_Tn, na posição do Unity (Centro_Reelo está centrado na origem; no Unity o Centro fica em +371,0 / +371,5).
import bpy
ORIG = r"D:/Pipa Verse/Pipa-Verse/cenarios/Mapa Relo City/Centro/Centro_Reelo.blend"
DX, DY = 371.0, 371.5
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = [n for n in src.objects]
todos = [o for o in dst.objects if o]
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
manter = set(); feitas = []
for t in [o for o in todos if o.name.startswith("Torre_T") and not o.name.startswith("Torre_T3_")]:
    n = t.name.split("_")[1]                     # T1, T2, ...
    col = bpy.data.collections.get("Torre_" + n) or bpy.data.collections.new("Torre_" + n)
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    ps = desc(t)
    for o in ps:
        col.objects.link(o); manter.add(o)
        o["torre"] = n
    t.location.x += DX; t.location.y += DY
    feitas.append((n, t.name, len(ps)))
bpy.data.batch_remove([o for o in todos if o not in manter])
bpy.context.view_layer.update()
print("torres trazidas:", sorted(feitas, key=lambda x: int(x[0][1:])))
