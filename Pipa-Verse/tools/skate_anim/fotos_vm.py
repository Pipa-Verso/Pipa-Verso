# 18/10/2026 — Fotos do que o player toca (vm_*): QUADROS = [(vm, quadro), ...]; 4 vistas em volta do corpo + zoom nos pés.
import bpy, os
from mathutils import Vector, Matrix
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; tr = bpy.data.objects.get("_Ver_Trilho")
import sys
_t = sys.modules.get("_skate_player")
if _t:
    _t.acao = "parado"
    try: bpy.app.timers.unregister(_t.tick)
    except Exception: pass
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 520, 560
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos\vm"; os.makedirs(PASTA, exist_ok=True)
for nome, f in QUADROS:
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    tm = a.get('trilho')
    if tr:
        tr.hide_set(not tm)
        if tm: tr.matrix_world = Matrix([tm[0:4], tm[4:8], tm[8:12], tm[12:16]])
    sc.frame_set(f); bpy.context.view_layer.update()
    PB = G.pose.bones; M = G.matrix_world
    c = M @ PB['Hips'].head - Vector((0, 0, 0.25))
    pes = (M @ PB['LeftFoot'].head + M @ PB['RightFoot'].head) / 2
    rt = (M @ PB['RightUpLeg'].head) - (M @ PB['LeftUpLeg'].head); rt.z = 0; rt.normalize(); fr = rt.cross(Vector((0, 0, 1)))
    for v, alvo, dv, dist in (("frente", c, fr + Vector((0, 0, 0.25)), 2.3), ("tras", c, -fr + Vector((0, 0, 0.25)), 2.3), ("lado", c, rt + Vector((0, 0, 0.15)), 2.3),
                              ("pes_frente", pes, fr + Vector((0, 0, 0.35)), 1.0), ("pes_tras", pes, -fr + Vector((0, 0, 0.35)), 1.0), ("pes_baixo", pes, fr * 0.6 - Vector((0, 0, 0.25)), 1.1)):
        rv.view_location = alvo; rv.view_distance = dist; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        sc.render.filepath = os.path.join(PASTA, f"{nome}_{f:02d}_{v}.png")
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
print("fotos vm ok", len(QUADROS))
