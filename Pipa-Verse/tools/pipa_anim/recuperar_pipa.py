import bpy
from mathutils import Vector
BK = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\pipa_genies_planar_aprovada_2026-10-05.blend"
with bpy.data.libraries.load(BK, link=False) as (src, dst):
    nomes = [n for n in src.actions if n.startswith("pipa_planar.0")]
    dst.actions = nomes
print("trazidas:", [a.name for a in dst.actions])
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; K = bpy.data.objects["pipa_planar"]
G.animation_data.action = bpy.data.actions["planar_APROVADA"]; K.hide_set(False)
# a certa: mão parada em relação à pipa em todos os quadros, na vareta (y ≈ 0,104 + punho)
for a in dst.actions:
    K.animation_data.action = a
    if K.animation_data.action_slot is None and len(a.slots): K.animation_data.action_slot = a.slots[0]
    ps = []
    for fr in (0, 15, 30):
        sc.frame_set(fr); ps.append(K.matrix_world.inverted() @ (G.matrix_world @ G.pose.bones["RightHand"].head))
    var = max((p - ps[0]).length for p in ps)
    print(a.name, "mão D na pipa q0", tuple(round(c, 3) for c in ps[0]), "variação", round(var * 1000, 1), "mm")
