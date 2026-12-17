# Conferência de uma ação de luta (kb): corpo contra corpo, tornozelo, tremor e fotos. ACAO, QUADROS_FOTO globais.
import bpy, math
from mathutils import Vector
ACAO = globals()["ACAO"]; FOTOS = globals().get("QUADROS_FOTO", (0,))
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/"
exec(compile(open(B + "checar_corpo.py", encoding="utf-8").read(), "checar_corpo.py", "exec"), {"__name__": "__main__", "ACAO": ACAO, "bpy": bpy})
sc = bpy.context.scene; sc["TZ_ACAO"] = ACAO; sc["TZ_APLICAR"] = 0
f = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\tornozelo.py"
exec(compile(open(f, encoding="utf-8").read(), f, "exec"), {"__name__": "__main__", "bpy": bpy})
G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]
n = int(bpy.data.actions[ACAO].frame_range[1]) + 1
OS = ("Hips", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg")
pos = {}
for fr in range(n):
    sc.frame_set(fr); pos[fr] = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OS}
trem = []
for b in OS:
    acc = [((pos[min(k + 1, n - 1)][b] - pos[k][b]) - (pos[k][b] - pos[max(k - 1, 0)][b])) for k in range(n)]
    for k in range(1, n - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
print("TREMOR:", len(trem), trem[:8])
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'; sc.render.resolution_x, sc.render.resolution_y = 420, 560
c = G.matrix_world.translation.copy(); c.z = 0.65
for fr in FOTOS:
    sc.frame_set(fr)
    for nome, d in (("frente", Vector((0.1, -1, 0.15))), ("lado", Vector((1, -0.05, 0.1))), ("tres", Vector((0.8, -1, 0.35)))):
        rv.view_location = c; rv.view_distance = 2.6; rv.view_perspective = 'PERSP'; rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(B + "kb/fotos/%s_%s_%02d.png" % (ACAO, nome, fr))
sp.overlay.show_overlays = True; sp.overlay.show_bones = False; sc.frame_set(0)
