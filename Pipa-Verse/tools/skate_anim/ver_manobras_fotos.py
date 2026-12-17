# 17/10/2026 — Fotos de conferência das manobras do ver_manobras.py (antes de mostrar ao Eduardo): mesmos cálculos, quadros-chave.
import os
_src = open(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\ver_manobras.py", encoding="utf-8").read()
exec(_src[:_src.index("trocar(); _tm.tick = tick")])
_tm.acao = "fotos"
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos\ver"
os.makedirs(PASTA, exist_ok=True); sc.render.resolution_x, sc.render.resolution_y = 520, 620
alvo = {"grind_50_50": (20,), "grind_5_0": (20,), "nosegrind": (20,), "smith": (20,), "feeble": (20,), "crooked": (20,), "lipslide": (20,), "tailslide": (20,), "darkslide": (20,), "casper": (10, 40), "nose_manual": (30,), "tre_flip": (7,)}
_tm.i = -1
for k in range(len(ORDEM)):
    trocar(); tipo, it = ORDEM[_tm.i]; chave = it if tipo != "grind" else it[0]
    if chave not in alvo: continue
    for f in alvo[chave]:
        sc.frame_set(f); bpy.context.view_layer.update(); aplicar(f); bpy.context.view_layer.update()
        c = G.matrix_world @ G.pose.bones['Hips'].head
        rv.view_location = Vector((c.x, c.y, c.z - 0.2)); rv.view_distance = 2.3
        rv.view_rotation = Vector((0.85, -0.85, 0.35)).normalized().to_track_quat('Z', 'Y')
        sc.render.filepath = os.path.join(PASTA, f"{chave}_{f:02d}.png")
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
G.matrix_world = G0
print("fotos ok")
