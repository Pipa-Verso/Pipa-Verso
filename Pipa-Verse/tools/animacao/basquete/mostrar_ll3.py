ORDEM_BQ = [("bq_lance_livre", "LANCE LIVRE"), ("bq_arremesso_3", "ARREMESSO DE 3")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
from mathutils import Vector
G = bpy.data.objects["Genies"]; P = G.pose.bones; aro = bpy.data.objects["Aro"]
for o in ("Tabela", "Aro"): bpy.data.objects[o].hide_set(False)
hips = G.matrix_world @ P['Hips'].head; fim = aro.matrix_world.translation
meio = (hips + fim) / 2; fwd = fim - hips; fwd.z = 0; fwd.normalize(); lado = fwd.cross(Vector((0, 0, 1))).normalized()
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; rv = area.spaces.active.region_3d
rv.view_rotation = (lado + Vector((0, 0, 0.22))).normalized().to_track_quat('Z', 'Y'); rv.view_location = meio + Vector((0, 0, 0.6)) - fwd * 0.6; rv.view_distance = 7.0
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.location = meio + Vector((0, 0, 2.0)) - fwd * 0.6; tx.rotation_euler = rv.view_rotation.to_euler()
print("câmera aberta com o aro")
