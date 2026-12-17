# Casas novas: fotografa cada CASA_<id> sozinho com câmera própria (render OpenGL, textura),
# frente 3/4 e fundo 3/4. ALVOS vazio = todas; fotos em tools/casas_novas/fotos/<id>[_fundo].png
import bpy, os, math
from mathutils import Vector, Euler

PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\fotos"
ALVOS = globals().get("ALVOS") or []
os.makedirs(PASTA, exist_ok=True)
cena = bpy.context.scene


def caixa(raiz):
    lo = Vector((1e18,) * 3); hi = Vector((-1e18,) * 3)
    for o in raiz.children_recursive:
        if o.type != 'MESH' or o.hide_render: continue
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
    return lo, hi


cam = bpy.data.objects.get("CAM_foto")
if not cam:
    cam = bpy.data.objects.new("CAM_foto", bpy.data.cameras.new("CAM_foto"))
    cena.collection.objects.link(cam)
cam.data.lens = 35; cam.data.clip_end = 3000
cena.camera = cam
cena.render.resolution_x, cena.render.resolution_y = 1400, 900
cena.render.engine = 'BLENDER_WORKBENCH'
sh = cena.display.shading
sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = True; sh.show_cavity = True
cena.display.shading.background_type = 'WORLD' if hasattr(sh, "background_type") else None

cols = {c.name: c for c in bpy.data.collections if c.name.startswith("MOD_")}
for raiz in [o for o in bpy.data.objects if o.name.startswith("CASA_")]:
    ident = raiz.name[5:]
    if ALVOS and ident not in ALVOS: continue
    for n, c in cols.items():
        c.hide_render = (n != "MOD_" + ident); c.hide_viewport = c.hide_render
    lo, hi = caixa(raiz)
    c = (lo + hi) / 2; tam = (hi - lo)
    raio = max(tam.x, tam.y, tam.z * 1.3)
    for yaw, suf in ((-35, ""), (145, "_fundo")):
        d = raio * 1.55
        dirv = Euler((0, 0, math.radians(yaw))).to_matrix() @ Vector((0, -1, 0))
        cam.location = c + dirv * d + Vector((0, 0, d * 0.45))
        cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cena.render.filepath = os.path.join(PASTA, ident + suf + ".png")
        bpy.ops.render.opengl(write_still=True, view_context=False)
    print(ident, "tam", [round(v, 2) for v in tam])
for c in cols.values():
    c.hide_render = False; c.hide_viewport = False
