import bpy, re
from mathutils import Vector
REF = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(REF, link=False) as (de, para):
    para.collections = ["Mapa_ObjetosMoradores", "Mapa_Barbearia"]
    nomes = list(de.objects)
vl = bpy.context.view_layer
for c in para.collections:
    bpy.context.scene.collection.children.link(c)
vl.update()
for c in para.collections:
    print("COL", c.name, len(c.all_objects))
    vistos = set()
    for o in c.all_objects:
        k = re.sub(r"[.\d]+$", "", o.name)
        if k in vistos or o.type != 'MESH': continue
        vistos.add(k)
        pts = [o.matrix_world @ Vector(b) for b in o.bound_box]
        mn = min(p.z for p in pts); mx = max(p.z for p in pts)
        print("   ", o.name, "dims", [round(v, 2) for v in o.dimensions], "z", round(mn, 2), round(mx, 2), "pai", o.parent.name if o.parent else None, {k2: o[k2] for k2 in o.keys() if not k2.startswith('_')} )
print([n for n in nomes if re.search(r"(?i)caixaglb|caixa_glb|banco|cadeira|sentar|assento", n)][:20])
for c in para.collections:
    for o in list(c.all_objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(c)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print("cena", len(bpy.data.objects))
