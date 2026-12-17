import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; K = bpy.data.objects["pipa_planar"]
for acao in ("planar_APROVADA", "pegar_pipa", "planar_APROVADA"):
    ad = G.animation_data; ad.action = bpy.data.actions[acao]
    print(acao, "slot:", ad.action_slot.identifier if ad.action_slot else None, "slots da ação:", [s.identifier for s in ad.action.slots])
    K.hide_set(False); sc.frame_set(15)
    p = K.matrix_world.inverted() @ (G.matrix_world @ G.pose.bones["RightHand"].head)
    print("   mão D no espaço da pipa (quadro 15):", tuple(round(c, 3) for c in p))
print("pipa slot:", K.animation_data.action_slot.identifier if K.animation_data.action_slot else None)
G.animation_data.action = bpy.data.actions["pegar_pipa"]; K.hide_set(True)
