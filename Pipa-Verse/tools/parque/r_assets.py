import bpy
from mathutils import Vector
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
quer = ["palmeira", "arvore_palmeira", "arvore_media", "arvore_media2", "arvore_grande", "arvore_arvore_media", "arvore_arvore_media2", "arvore_arvore_grande",
        "Tree_01_A_LOD1", "Tree_02_B_LOD1", "Tree_Willow_B_LOD1", "Tree_01_A_LOD0", "Bush_01_LOD1", "Poste_01", "Poste_02", "Poste_44", "Poste_44.001", "Poste_44_Liso", "Poste_44_Madeira"]
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    sb = [n for n in src.objects if n.startswith("SM_FoliageBush")][:1]
    dst.objects = [n for n in quer if n in src.objects] + sb
lib = bpy.data.collections.get("Biblioteca_assets") or bpy.data.collections.new("Biblioteca_assets")
if lib.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(lib)
for o in dst.objects:
    if o and o.name not in lib.objects: lib.objects.link(o)
bpy.context.view_layer.update()
for o in sorted(lib.objects, key=lambda o: o.name):
    s = f"{o.name:26s} {o.type:6s} pai={o.parent.name if o.parent else '-':14s} loc={tuple(round(v,2) for v in o.matrix_world.translation)} esc={tuple(round(v,3) for v in o.matrix_world.to_scale())}"
    if o.type == 'MESH':
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
        lb = [Vector(c) for c in o.bound_box]
        s += f" dim={tuple(round(mx[i]-mn[i],2) for i in range(3))} zmin_rel={round(mn[2]-o.matrix_world.translation.z,2)} faces={len(o.data.polygons)} mats={[m.name for m in o.data.materials if m][:4]} malha={o.data.name}"
    print(s)
