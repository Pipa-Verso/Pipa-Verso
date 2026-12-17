import bpy, re
from mathutils import Vector
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    nomes = list(src.objects)
def pick(rx, n):
    return [x for x in nomes if re.match(rx, x)][:n]
quer = pick(r"Degrau_C", 6) + pick(r"EscadaLaje", 4) + pick(r"piso", 3) + pick(r"ferro", 3) + pick(r"alvenaria", 3) + pick(r"Poste_", 2) + pick(r"calcada", 4) + pick(r"asfalto", 3) + pick(r"palmeira", 2) + pick(r"Tree_01_A_LOD", 1) + pick(r"Tree_02_B_LOD", 1) + pick(r"Tree_Willow", 1) + pick(r"Bush_01", 1) + pick(r"Morro_miolo", 1) + pick(r"inst24_1", 1) + pick(r"Casa_G1_Porta", 2) + pick(r"Casa_G1_Janela", 2) + pick(r"Objeto_", 3) + pick(r"Object", 3) + pick(r"grama", 2) + pick(r"giro", 2)
quer += [x for x in nomes if re.search(r"(?i)banco|meio|guia|faixa|toldo|Porta", x)][:12]
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    dst.objects = quer
col = bpy.data.collections.new("TMP_ref")
bpy.context.scene.collection.children.link(col)
for o in dst.objects:
    if o is None: continue
    col.objects.link(o)
bpy.context.view_layer.update()
for o in dst.objects:
    if o is None: continue
    if o.type == 'MESH':
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
        mx = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
        d = mx - mn
        mats = [m.name for m in o.data.materials if m][:3]
        print(f"{o.name:40s} dim {d.x:7.2f} {d.y:7.2f} {d.z:7.2f}  z {mn.z:7.2f}..{mx.z:7.2f} faces {len(o.data.polygons):6d} pai {o.parent.name if o.parent else '-'} mats {mats}")
    else:
        print(f"{o.name:40s} {o.type} loc {tuple(round(v,2) for v in o.matrix_world.translation)}")
# limpa
for o in list(col.objects):
    bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(col)
bpy.ops.outliner.orphans_purge(do_recursive=True)
print("limpo", len(bpy.data.objects))
