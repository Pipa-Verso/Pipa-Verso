# 28/10/2026: luz de dia + fotos de conferência pelo viewport (render.opengl com view_context, como na pipa aprovada).
import bpy, math, os
from mathutils import Vector
FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/fotos"
os.makedirs(FOTOS, exist_ok=True)
sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
try: sc.view_settings.view_transform = 'AgX'
except Exception: pass
w = bpy.data.worlds.get("Mundo_foto") or bpy.data.worlds.new("Mundo_foto"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes["Background"]; bg.inputs["Color"].default_value = (0.55, 0.68, 0.85, 1); bg.inputs["Strength"].default_value = 0.8
col = bpy.data.collections.get("Foto") or bpy.data.collections.new("Foto")
if col.name not in sc.collection.children: sc.collection.children.link(col)
def luz(nome, tipo, pos, rot, energia, tam=1.0):
    o = bpy.data.objects.get(nome)
    if not o:
        d = bpy.data.lights.new(nome, tipo); o = bpy.data.objects.new(nome, d); col.objects.link(o)
    o.data.energy = energia
    if tipo == 'AREA': o.data.size = tam
    o.location = pos; o.rotation_euler = [math.radians(a) for a in rot]; return o
s = luz("Sol", 'SUN', (0, -3, 5), (55, 0, 20), 3.5); s.data.angle = math.radians(4)
cam = bpy.data.objects.get("Cam_foto")
if not cam: cd = bpy.data.cameras.new("Cam_foto"); cam = bpy.data.objects.new("Cam_foto", cd); col.objects.link(cam)
sc.camera = cam
def caixa(nomes):
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for n in nomes:
        c = bpy.data.collections.get(n)
        for o in (c.all_objects if c else []):
            if o.type != 'MESH': continue
            for v in o.bound_box:
                p = o.matrix_world @ Vector(v); lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
    return lo, hi
def foto(nome, alvo_nomes=None, pos=None, alvo=None, lente=50, folga=1.15):
    if alvo_nomes:
        lo, hi = caixa(alvo_nomes); c = (lo + hi) / 2; tam = max(hi.x - lo.x, (hi.z - lo.z) * 1.6)
        alvo = c; pos = c + Vector((0, -tam * folga * lente / 36, 0))
    cam.location = Vector(pos); d = Vector(alvo) - cam.location
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lente; cam.data.clip_start = 0.005; cam.data.clip_end = 500
    sc.render.filepath = f"{FOTOS}/{nome}.png"
    for wi in bpy.context.window_manager.windows:
        for a in wi.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'
                sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True; sp.overlay.show_overlays = False
                with bpy.context.temp_override(window=wi, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    bpy.ops.render.opengl(write_still=True, view_context=True)
                break
    print("foto", nome)
for n in FOTOS_PEDIDAS: foto(n, [n])
for n, p, a, l in FOTOS_PERTO: foto(n, None, p, a, l)
