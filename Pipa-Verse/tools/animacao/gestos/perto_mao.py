import bpy, os, math
from mathutils import Quaternion
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
def foto(acao, f, osso, nome, ang=0):
    arm.animation_data.action = bpy.data.actions[acao]; sc.frame_set(f); bpy.context.view_layer.update()
    fwd = (arm.matrix_world.to_3x3() @ (P['RightToeBase'].head - P['RightFoot'].head)); fwd.z = 0; fwd.normalize()
    d = Quaternion((0, 0, 1), math.radians(ang)) @ fwd
    rv.view_location = arm.matrix_world @ P[osso].head; rv.view_distance = 0.7; rv.view_rotation = (-d).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/" + nome
        bpy.ops.render.opengl(write_still=True, view_context=True)
foto('gesto_acenar_APROVADA', 45, 'RightHand', 'mao_acenar45.png')
foto('gesto_gesticular', 38, 'RightHand', 'mao_gest38.png')
foto('gesto_gesticular', 38, 'LeftHand', 'mao_gest38e.png')
arm.animation_data.action = bpy.data.actions['gesto_gesticular']
print("ok")
