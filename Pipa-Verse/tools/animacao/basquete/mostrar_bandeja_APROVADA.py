# Toca a bandeja em laço (corre para a frente até o aro): câmera de lado, aberta para pegar a corrida, o salto e o aro.
ORDEM_BQ = [("bq_bandeja", "BANDEJA (nova)")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
from mathutils import Vector
G = bpy.data.objects["Genies"]; P = G.pose.bones; sc = bpy.context.scene
sc.frame_set(0); a0 = G.matrix_world @ P['Hips'].head; sc.frame_set(40); a1 = G.matrix_world @ P['Hips'].head; sc.frame_set(0)
aro = bpy.data.objects.get("Aro"); fim = aro.matrix_world.translation if aro else a1
meio = (a0 + fim) / 2; fwd = (fim - a0); fwd.z = 0; fwd.normalize(); lado = fwd.cross(Vector((0, 0, 1))).normalized()
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; rv = area.spaces.active.region_3d
rv.view_rotation = (lado + Vector((0, 0, 0.18))).normalized().to_track_quat('Z', 'Y'); rv.view_location = meio + Vector((0, 0, 0.3)); rv.view_distance = 5.2
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.location = meio + Vector((0, 0, 1.6)); tx.rotation_euler = rv.view_rotation.to_euler()
print("câmera da bandeja ajustada")
