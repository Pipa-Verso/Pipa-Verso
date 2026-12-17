# P01c 23/11/2026 — fotos do viewport (opengl, view_context=True) da remada: corpo inteiro de lado / frente / cima e zoom nos pés.
# fotos(corpo, skate, quadros, prefixo, zoom=[quadros]) — devolve a vista do usuário como estava.
import bpy, os
from mathutils import Vector
PASTA_F = r"D:\Pipa Verse\Pipa-Verse\production\qa\evidence\pedidos_2026-11-23\p01c_remada"; os.makedirs(PASTA_F, exist_ok=True)
VISTAS = {"lado": (Vector((-1, 0, 0.08)), 2.1), "ladoE": (Vector((1, 0, 0.08)), 2.1), "frente": (Vector((0, -1, 0.08)), 2.1), "cima": (Vector((0, -0.02, 1)), 2.0), "tras": (Vector((0, 1, 0.08)), 2.1)}
ZOOMS = {"zcima": (Vector((0, -0.02, 1)), 0.62), "zlado": (Vector((-1, 0, 0.25)), 0.62), "zladoE": (Vector((1, 0, 0.25)), 0.62), "ztras": (Vector((0, 1, 0.45)), 0.62), "zfrente": (Vector((0, -1, 0.45)), 0.62), "zbaixo": (Vector((-0.5, -0.6, 1.0)), 0.55)}


def fotos(corpo, skate, quadros, prefixo, zoom=(), vistas=("lado", "frente", "cima"), zooms=("zfrente", "zlado", "ztras", "zbaixo"), zc=("LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot"), zdist=1.0):
    G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
    w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
    antes = (rv.view_location.copy(), rv.view_distance, rv.view_perspective, rv.view_rotation.copy(), sp.overlay.show_overlays, sp.shading.type, sc.render.resolution_x, sc.render.resolution_y, sc.render.filepath, sc.render.resolution_percentage)
    lab = bpy.data.objects.get('_Nome_Anim'); lab_h = lab.hide_viewport if lab else None
    if lab: lab.hide_viewport = True
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_percentage = 100
    G.animation_data.action = bpy.data.actions[corpo]; SK.animation_data.action = bpy.data.actions[skate]
    mk = bpy.data.objects['Default'].modifiers.get('P01c_mascara')
    if mk: mk.show_viewport = True
    feitas = []
    for f in sorted(set(quadros) | set(zoom)):
        sc.frame_set(f); bpy.context.view_layer.update()
        P = G.pose.bones; Wm = G.matrix_world
        lista = []
        if f in quadros:
            c = Wm @ P['Hips'].head; c = Vector((c.x, c.y, 0.62))
            lista += [(v, VISTAS[v], c, (760, 760)) for v in vistas]
        if f in zoom:
            c = sum(((Wm @ P[b].head) for b in zc), Vector((0, 0, 0))) / len(zc)
            lista += [(v, (ZOOMS[v][0], ZOOMS[v][1] * zdist), c, (760, 620)) for v in zooms]
        for v, (dv, dist), c, res in lista:
            sc.render.resolution_x, sc.render.resolution_y = res
            rv.view_location = c; rv.view_distance = dist; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
            sc.render.filepath = os.path.join(PASTA_F, f"{prefixo}_q{f:02d}_{v}.png")
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
            feitas.append(os.path.basename(sc.render.filepath))
    rv.view_location, rv.view_distance, rv.view_perspective, rv.view_rotation, sp.overlay.show_overlays, sp.shading.type, sc.render.resolution_x, sc.render.resolution_y, sc.render.filepath, sc.render.resolution_percentage = antes
    if lab: lab.hide_viewport = lab_h
    return feitas
