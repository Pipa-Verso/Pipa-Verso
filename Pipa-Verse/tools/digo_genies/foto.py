# 28/10/2026: luz de dia + fotos de conferência pelo viewport (render.opengl com view_context, como na pipa aprovada).
import bpy, math, os
from mathutils import Vector
FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/digo_genies/fotos"
os.makedirs(FOTOS, exist_ok=True)
sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
try: sc.view_settings.view_transform = 'Standard'   # 29/10: AgX desbotava cor saturada; Standard = perto do jogo
except Exception: pass
sc.view_settings.exposure = -0.6   # Standard estoura os claros com o sol de 4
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


def ver(nome, mostrar, vista='frente', lente=50, folga=1.15, z=None, perto=None):
    """Mostra só as coleções pedidas e fotografa de frente/lado/costas/34. perto=(centro, distancia) para zoom."""
    for c in bpy.data.collections:
        if c.name == 'Foto': continue
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = c.name not in mostrar
    dirs = {'frente': (0, -1, 0), 'costas': (0, 1, 0), 'lado': (1, 0, 0), 'lado2': (-1, 0, 0), '34': (0.7, -0.7, 0.15), '34c': (0.75, 0.65, 0.12), 'baixo': (0.2, -0.75, -0.6)}
    d = Vector(dirs[vista]).normalized()
    if perto:
        c, dist = Vector(perto[0]), perto[1]
    else:
        lo, hi = caixa(mostrar); c = (lo + hi) / 2
        if z is not None: c.z = z
        dist = max(hi.x - lo.x, hi.y - lo.y, (hi.z - lo.z) * 1.6) * folga * lente / 36
    foto(nome, None, c + d * dist, c, lente)
    return f"{FOTOS}/{nome}.png"


def hdri(caminho=r"D:/Pipa Verse/Pipa-Verse/Texturas gratuitas/polyhaven/hdri/studio_small_08_1k.hdr", forca=1.0):
    """Reflexos de estúdio (metal/tecido) sem mudar o fundo cinza da foto: raio de câmera vê a cor, o resto vê o HDRI."""
    nt = w.node_tree; ns = nt.nodes
    for n in [n for n in ns if n.name in ('hdri_env', 'hdri_mix', 'hdri_lp', 'hdri_bg')]: ns.remove(n)
    env = ns.new('ShaderNodeTexEnvironment'); env.name = 'hdri_env'; env.image = bpy.data.images.load(caminho, check_existing=True)
    bh = ns.new('ShaderNodeBackground'); bh.name = 'hdri_bg'; bh.inputs['Strength'].default_value = forca
    nt.links.new(env.outputs[0], bh.inputs['Color'])
    lp = ns.new('ShaderNodeLightPath'); lp.name = 'hdri_lp'
    mx = ns.new('ShaderNodeMixShader'); mx.name = 'hdri_mix'
    nt.links.new(lp.outputs['Is Camera Ray'], mx.inputs[0]); nt.links.new(bh.outputs[0], mx.inputs[1]); nt.links.new(bg.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], ns['World Output'].inputs['Surface'])
