# Fotos de conferência das manobras (OpenGL do viewport): visão geral de 2 lados + zoom em tornozelos, joelhos, punhos,
# cotovelos. Uso: FOTOS_G = {"manual": [0, 10, 20]}; exec(...). Saída: tools/bike_anim/fotos/manobras/<id>_q<f>_<vista>.png
import bpy, os
from mathutils import Vector, Matrix
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos\manobras"; os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]
PECAS = {o.name: o for o in BR.children}
FRENTE = [n for n in PECAS if n.startswith(("Bars", "Stem", "Forks", "Front", "Grip", "Silver")) or n in ("Peg.002", "Peg.003")]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
reg = [r for r in area.regions if r.type == 'WINDOW'][0]
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
sc.render.resolution_x, sc.render.resolution_y = 900, 700; sc.render.resolution_percentage = 100
ns = bpy.app.driver_namespace
try:
    from bpy.app import timers
    for f_ in list(getattr(timers, "_registered", [])): pass
except Exception: pass


def _slot(ad, a):
    ad.action = a
    if a is not None and hasattr(ad, "action_slot") and a.slots: ad.action_slot = a.slots[0]


def montar(m):
    G.animation_data_create(); BR.animation_data_create()
    _slot(G.animation_data, bpy.data.actions["bmx_" + m]); _slot(BR.animation_data, bpy.data.actions.get("bmx_" + m + "_bike"))
    for n, o in PECAS.items():
        o.animation_data_create()
        _slot(o.animation_data, bpy.data.actions.get(f"bmx_{m}_peca_{n}") or bpy.data.actions.get(f"bmx_{m}_guidao_{n}"))
        if o.animation_data.action is None and ("loc_th0_" + n) in BR:                 # pedivela nivelado, roda parada
            v = list(BR["loc_th0_" + n]); o.matrix_local = Matrix([v[k * 4:k * 4 + 4] for k in range(4)])


def osso(b): return G.matrix_world @ G.pose.bones[b].head


VISTAS = {
    "lado": (Vector((-1.0, 0.0, 0.25)), 2.6, None), "frente": (Vector((-0.6, -1.0, 0.35)), 2.6, None),
    "pes": (Vector((-1.0, -0.3, 0.2)), 0.9, lambda: (osso("LeftFoot") + osso("RightFoot")) / 2),
    "joelhos": (Vector((-0.8, -0.8, 0.3)), 0.9, lambda: (osso("LeftLeg") + osso("RightLeg")) / 2),
    "maos": (Vector((-0.7, -0.9, 0.6)), 0.9, lambda: (osso("LeftHand") + osso("RightHand")) / 2),
    "cotovelos": (Vector((-0.9, 0.3, 0.5)), 1.0, lambda: (osso("LeftForeArm") + osso("RightForeArm")) / 2),
}
feitas = []
for m, quadros in FOTOS_G.items():
    montar(m)
    for f in quadros:
        sc.frame_set(f); bpy.context.view_layer.update()
        bpy.context.view_layer.update()
        centro0 = (osso("Hips") + BR.matrix_world.translation) / 2 + Vector((0, 0, 0.15))
        for nome, (d, dist, alvo) in VISTAS.items():
            rv.view_location = alvo() if alvo else centro0; rv.view_distance = dist; rv.view_perspective = 'PERSP'
            rv.view_rotation = (-d).normalized().to_track_quat('-Z', 'Y')
            sc.render.filepath = os.path.join(SAIDA, f"{m}_q{f:02d}_{nome}.png")
            with bpy.context.temp_override(window=w, area=area, region=reg):
                bpy.ops.render.opengl(write_still=True, view_context=True)
            feitas.append(sc.render.filepath)
sp.overlay.show_overlays = True
print(len(feitas), "fotos em", SAIDA)
