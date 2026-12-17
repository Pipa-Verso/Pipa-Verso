import bpy, mathutils, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
D = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/"
ref = bpy.data.collections["Ref_Assets_T3"]
with bpy.data.libraries.load(D + "Elevator_t3.blend", link=False) as (src, dst):
    dst.objects = list(src.objects)
for o in dst.objects: ref.objects.link(o)
def raizes(pref):
    return [o for o in ref.objects if o.parent is None and pref(o)]
def caixa(objs):
    bb = [o.matrix_world @ mathutils.Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
    return mn, mx
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
sofa = [o for o in ref.objects if o.name == "Sketchfab_model"][0]
balc = [o for o in ref.objects if o.name == "root"][0]
elev = [o for o in dst.objects if o.parent is None]
sofa.scale = (0.0254,) * 3 if sofa.scale[0] > 0.5 else sofa.scale
bpy.context.view_layer.update()
for nome, objs, alvo in (("sofa", desc(sofa), (440, 500)), ("balcao", desc(balc), (450, 500)), ("elevador", sum((desc(o) for o in elev), []), (460, 500))):
    rs = [o for o in objs if o.parent is None]
    mn, mx = caixa(objs); c = mathutils.Vector(((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, mn[2]))
    for r in rs: r.location += mathutils.Vector((alvo[0], alvo[1], 0)) - c
    bpy.context.view_layer.update(); mn, mx = caixa(objs)
    print(nome, "tamanho", [round(mx[i] - mn[i], 3) for i in range(3)])
for o in sorted(sum((desc(o) for o in elev), []), key=lambda o: o.name):
    if o.type == 'MESH':
        mn, mx = caixa([o]); print("  elev", o.name, [round(mx[i] - mn[i], 3) for i in range(3)], "centro", [round((mn[i] + mx[i]) / 2 - (460, 500, 0)[i], 3) for i in range(3)], [m.name for m in o.data.materials])
foto_lib.foto("a1_sofa", (440, 500, 0.5), 7, 200, 25)
foto_lib.foto("a2_balcao", (450, 500, 0.5), 4, 200, 25)
foto_lib.foto("a3_elevador", (460, 500, 1.2), 6, 200, 15)
