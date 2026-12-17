# 18/10/2026 — Acha, por ação, o quadro e o ponto da malha da perna/virilha mais esticado e mais amassado e fotografa de perto.
ACOES_PES = []; ACOES_M = []
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/conferir_malha_pernas.py", encoding="utf-8").read())
import os
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 360, 360
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos\pior"; os.makedirs(PASTA, exist_ok=True)
for nome in ACOES_PIOR:
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions.get(nome + "_skate"); n = int(a.frame_range[1]) + 1
    hi = (0, 0, 0); lo = (9, 0, 0)
    for f in range(0, n, 2):
        sc.frame_set(f); upd(); vs = _malha()
        for i, j, l0 in _ARE:
            r = (vs[i] - vs[j]).length / l0
            if r > hi[0]: hi = (r, f, i)
            if r < lo[0]: lo = (r, f, i)
    for tag, (r, f, i) in (("estica", hi), ("amassa", lo)):
        sc.frame_set(f); upd(); vs = _malha(); c = vs[i]
        print(f"PIOR {nome} {tag} {r:.2f}x q{f} {_DONO[i]}")
        for v, dv in (("a", Vector((1, -1, 0.3))), ("b", Vector((-1, 1, -0.2)))):
            rv.view_location = c; rv.view_distance = 0.45; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
            sc.render.filepath = os.path.join(PASTA, f"{nome}_{tag}_{v}.png")
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
