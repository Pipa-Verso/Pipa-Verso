# Foto de cada modelo de 4 lados (−Y, +X, +Y, −X) para achar a fachada com a porta.
import bpy, os, math
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\fotos"
cena = bpy.context.scene; cam = bpy.data.objects["CAM_foto"]; cam.data.type = 'PERSP'; cena.camera = cam
cena.render.resolution_x, cena.render.resolution_y = 700, 450
cols = {c.name: c for c in bpy.data.collections if c.name.startswith("MOD_")}
for raiz in [o for o in bpy.data.objects if o.name.startswith("CASA_")]:
    ident = raiz.name[5:]
    for n, c in cols.items(): c.hide_viewport = c.hide_render = (n != "MOD_" + ident)
    ps = [o.matrix_world @ Vector(c) for o in raiz.children_recursive if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))); hi = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
    c = (lo + hi) / 2; r = max(hi - lo) * 1.3
    for k, (nome, v) in enumerate((("mY", (0, -1)), ("pX", (1, 0)), ("pY", (0, 1)), ("mX", (-1, 0)))):
        cam.location = c + Vector((v[0] * r, v[1] * r, r * 0.35))
        cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cena.render.filepath = os.path.join(P, f"lado_{ident}_{nome}.png")
        bpy.ops.render.opengl(write_still=True, view_context=False)
for c in cols.values(): c.hide_viewport = c.hide_render = False
