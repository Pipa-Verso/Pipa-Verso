import bpy
from mathutils import Matrix
N = bpy.data.objects["Digo_genies"]; G = bpy.data.objects["Genies"]
for pb in N.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.matrix_basis = Matrix.Identity(4)
N.matrix_world = G.matrix_world.copy()
a = bpy.data.actions.get(N.get("acao_guardada") or "digo_pedalar_sentado_bmx")
N.animation_data.action = a
bpy.data.objects["Digo_corpo"].hide_set(True)      # escondido até a pegada ser conferida
bpy.context.scene.frame_set(0); print("de volta à bike")
