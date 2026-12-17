import bpy, math
from mathutils import Vector as V, Euler, Quaternion
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; ac = arm.animation_data.action; arm.animation_data.action = None
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges if g.data.vertices[e.vertices[0]].co.y < -0.45 and g.data.vertices[e.vertices[0]].co.z > 0.5]
def ruins():
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return sum(1 for r in rs if r > 1.5 or r < 0.6), round(max(rs), 2), round(min(rs), 2)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; arm.hide_set(True)
POSES = {"rep": {}, "orelhas_tras": {"orelha.E": (0, 45, 0), "orelha.D": (0, -45, 0)}, "orelhas_deitadas": {"orelha.E": (-50, 30, 0), "orelha.D": (-50, -30, 0)},
         "orelha_frente": {"orelha.E": (15, -20, 0), "orelha.D": (15, 20, 0)}, "olhar_lado": {"olho.E": (0, 0, 20), "olho.D": (0, 0, 20)}}
for nome, P in POSES.items():
    for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'; pb.location = (0, 0, 0); pb.rotation_euler = (0, 0, 0)
    for b, r in P.items(): arm.pose.bones[b].rotation_euler = tuple(math.radians(x) for x in r)
    bpy.context.view_layer.update(); print(nome, "ruins/máx/mín", ruins())
    for vn, rot in (("34", (75, 0, -40)), ("tras", (70, 0, 160))):
        r3.view_location = V((-0.03, -0.66, 0.70)); r3.view_distance = 0.55; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 700; sc.render.resolution_y = 520; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\rt_{nome}_{vn}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0)
arm.animation_data.action = ac; sp.overlay.show_overlays = True
