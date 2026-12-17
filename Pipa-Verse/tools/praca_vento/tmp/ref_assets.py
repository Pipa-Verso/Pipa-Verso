import bpy, re
from mathutils import Vector
REF = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
# limpa o que sobrou das medições
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for _ in range(3): bpy.ops.outliner.orphans_purge(do_recursive=True) if False else None
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
with bpy.data.libraries.load(REF, link=False) as (de, para):
    para.collections = ["Modelos_aberturas", "Mapa_ModelosCenario"]
for c in para.collections:
    print("COL", c.name, len(c.all_objects))
    for o in c.all_objects:
        if o.type == 'MESH':
            print("   ", o.name, "pai", o.parent.name if o.parent else None, "dims", [round(v,2) for v in o.dimensions], "verts", len(o.data.vertices), "mesh", o.data.name, "mats", [m.name for m in o.data.materials if m][:4])
        else:
            print("   ", o.name, o.type, "filhos", len(o.children))
# quem usa Box060_Bancos / Folhas01
with bpy.data.libraries.load(REF, link=False) as (de, para2):
    nomes = list(de.objects)
print([n for n in nomes if re.search(r"(?i)banc|bench|lixe|folhas|Box060", n)][:30])
for c in para.collections:
    bpy.data.collections.remove(c)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print("cena:", len(bpy.data.objects))
