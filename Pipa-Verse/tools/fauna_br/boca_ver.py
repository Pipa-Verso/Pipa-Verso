import bpy, math, bmesh
from mathutils import Vector as V, Euler
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; ac = arm.animation_data.action; arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update(); arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.overlay.show_overlays = True; sp.overlay.show_wireframes = True; sp.overlay.wireframe_threshold = 1.0; sp.shading.type = 'SOLID'
sp.overlay.show_floor = False; sp.overlay.show_axis_x = False; sp.overlay.show_axis_y = False
for nome, rot, alvo, d in (("boca_lado", (90, 0, -90), (0.01, -0.76, 0.62), 0.32), ("boca_frente", (90, 0, 0), (0.01, -0.80, 0.62), 0.32), ("boca_baixo", (150, 0, 0), (0.01, -0.76, 0.58), 0.32)):
    r3.view_perspective = 'PERSP'; r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 800; sc.render.resolution_y = 600; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_wireframes = False; sp.shading.type = 'MATERIAL'; sp.overlay.show_floor = True; sp.overlay.show_axis_x = True; sp.overlay.show_axis_y = True
arm.animation_data.action = ac
# borda aberta (lábio separado) perto da boca?
bm = bmesh.new(); bm.from_mesh(g.data); bord = [e for e in bm.edges if e.is_boundary]
bb = [e for e in bord if all(v.co.y < -0.68 and v.co.z < 0.66 for v in e.verts)]
print("arestas de borda totais", len(bord), "| perto da boca", len(bb)); bm.free()
