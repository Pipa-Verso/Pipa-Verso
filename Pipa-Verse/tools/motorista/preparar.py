# Motoristas (06/10/2026, Eduardo: "todo carro andando precisa ter um npc dentro"). Arquivo motorista_genies.blend (cópia do
# bike_genies: mesmo avatar Genies). Esconde a bike e traz os 4 veículos de carros_animados.blend na posição de repouso,
# girados 180° (o avatar olha para -Y): referencial da pose = centro do carro no chão, frente = frente do avatar.
import bpy
from mathutils import Matrix
G = bpy.data.objects["Genies"]
for o in bpy.data.objects:
    if o.name not in ("Genies", "Default") and o.parent != G and o.type in ('MESH', 'EMPTY', 'CURVE') and not o.name.startswith("Genies"):
        o.hide_set(True); o.hide_render = True
CA = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_animados.blend"
for nome in ("Fusca", "Chevette", "Kia", "Onibus"):
    if bpy.data.collections.get("Mot_" + nome): continue
    with bpy.data.libraries.load(CA, link=False) as (src, dst):
        dst.collections = [nome]
    col = dst.collections[0]; col.name = "Mot_" + nome; bpy.context.scene.collection.children.link(col)
    raiz = next(o for o in col.objects if o.name.startswith("Veiculo_"))
    for o in col.all_objects:
        o.animation_data_clear()
        if o.name.endswith("_LOD1"): o.hide_set(True)
    raiz.location = (0, 0, 0); raiz.rotation_euler = (0, 0, 3.14159265)
    for o in col.all_objects:
        if "_Pivo_" in o.name or "_Roda_" in o.name: o.rotation_euler = (0, 0, 0)
    if nome != "Fusca": col.hide_viewport = True
print("veículos:", [c.name for c in bpy.data.collections if c.name.startswith("Mot_")])
bpy.ops.wm.save_mainfile()
