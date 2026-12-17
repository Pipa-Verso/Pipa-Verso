import bpy, math
from mathutils import Vector as V, Euler
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzD.py", encoding="utf-8").read())
arm.hide_set(True); P = arm.pose.bones; pesc = (P["pescoco"].head + P["cabeca"].head) / 2; omb = (P["escapula.E"].tail + P["escapula.D"].tail) / 2; qd = (P["coxa.E"].head + P["coxa.D"].head) / 2
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for nome, rot, alvo, d in (("pesc_cima", (35, 0, -60), pesc, 0.7), ("pesc_baixo", (70, 0, -120), pesc, 0.7), ("omb", (60, 0, -100), omb, 0.8), ("quad", (60, 0, -80), qd, 0.8), ("rosto", (75, 0, 10), P["cabeca"].tail, 0.8), ("geral", (65, 0, -120), V((0, 0, 0.2)), 2.4)):
    r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 700; sc.render.resolution_y = 450; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\lzc_{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
