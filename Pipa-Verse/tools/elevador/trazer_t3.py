# Traz a torre T3 (e o que for filho dela) do Centro_Reelo.blend para este arquivo novo, sem tocar no original.
import bpy
ORIG = r"D:/Pipa Verse/Pipa-Verse/cenarios/Mapa Relo City/Centro/Centro_Reelo.blend"
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = [n for n in src.objects]
todos = [o for o in dst.objects if o is not None]
t3 = [o for o in todos if o.name.startswith("Torre_T3")]
print("torres:", sorted(o.name for o in todos if o.name.startswith("Torre_")))
raiz = t3[0]
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
manter = desc(raiz)
# escada de agarrar da T3 (objeto com prop escada_mao perto da torre)
esc = [o for o in todos if "escada_mao" in o.keys() and o not in manter]
col = bpy.data.collections.new("Torre_T3"); bpy.context.scene.collection.children.link(col)
for o in manter: col.objects.link(o)
print("raiz", raiz.name, "loc", tuple(round(v, 2) for v in raiz.location), "filhos", len(manter))
print("escadas com prop:", len(esc))
fora = [o for o in todos if o not in manter and o not in esc]
bpy.data.batch_remove(fora)
bpy.context.view_layer.update()
import mathutils
bb = [o.matrix_world @ mathutils.Vector(c) for o in manter if o.type == 'MESH' for c in o.bound_box]
mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
print("caixa T3 mundo", [round(v, 2) for v in mn], [round(v, 2) for v in mx])
perto = [o for o in esc if mn[0] - 10 < o.matrix_world.translation.x < mx[0] + 10 and mn[1] - 10 < o.matrix_world.translation.y < mx[1] + 10]
for o in perto: print("escada perto:", o.name, tuple(round(v, 2) for v in o.matrix_world.translation), dict(o.items()).get("escada_mao"))
