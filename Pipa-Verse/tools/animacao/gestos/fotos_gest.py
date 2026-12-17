ACAO='gesto_gesticular'; QUADROS=[0,20,30,38,46,62,74,86,100,112]
# Fotos das fases de uma ação (viewport OpenGL, de frente e de lado), para conferir antes de mostrar.
import bpy, os, math
from mathutils import Vector
ACAO = globals().get('ACAO', 'gesto_acenar'); QUADROS = globals().get('QUADROS', [0, 8, 14, 22, 30, 40, 50, 62, 76, 86])
pasta = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos"
arm = bpy.data.objects['Genies']; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions[ACAO]
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
reg = next(r for r in area.regions if r.type == 'WINDOW'); sp = area.spaces.active
sc.render.resolution_x, sc.render.resolution_y = 640, 720
P = arm.pose.bones
for lado, ang in (("frente", 0.0), ("lado", 90.0)):
    for q in QUADROS:
        sc.frame_set(q); bpy.context.view_layer.update()
        alvo = arm.matrix_world @ P['Spine2'].head
        rv = sp.region_3d; rv.view_perspective = 'PERSP'; rv.view_distance = 2.6; rv.view_location = alvo
        # Genies olha para -Y no Blender? usa a direção dos pés para achar a frente
        fwd = (arm.matrix_world.to_3x3() @ (P['RightToeBase'].head - P['RightFoot'].head)); fwd.z = 0; fwd.normalize()
        from mathutils import Quaternion, Matrix
        d = Quaternion((0, 0, 1), math.radians(ang)) @ fwd
        olhar = -d
        rv.view_rotation = olhar.to_track_quat('-Z', 'Y')
        with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
            sc.render.filepath = os.path.join(pasta, f"{ACAO}_{lado}_{q:02d}.png")
            bpy.ops.render.opengl(write_still=True, view_context=True)
print("fotos ok")
