# o12h 13/11/2026 — roda DENTRO do Blender (MCP): renderiza "recortes" de folhagem do LOD0 de cada planta (câmera ortográfica
# encostada na copa, só uma fatia de 22–35 cm de profundidade), com céu branco uniforme e as folhas do fundo um pouco mais escuras
# (profundidade). Viram os tufos do atlas (atlas_folhas.py). Saída: lowpoly_tex/brutos/<planta>_<l|t><k>.png
import bpy, math, os
from mathutils import Vector

sc = bpy.context.scene
cam = bpy.data.objects["CamCluster"]; cd = cam.data
sc.render.use_compositing = False
sc.render.resolution_x = sc.render.resolution_y = 512
sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
bg = sc.world.node_tree.nodes.get('Background'); bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 1.0
ESCONDER = [bpy.data.objects.get("Sol"), bpy.data.objects.get("Chao")]
for e in ESCONDER:
    if e: e.hide_render = True
ESCURO_P = {"Arbusto_A": 0.62, "Arbusto_B": 0.62, "Vinca_vermelha": 0.85, "Vinca_rosa": 0.85, "Vinca_branca": 0.85}   # folha do fundo da fatia
ESCURO = 0.62


def prof(fmin, fmax):
    for m in bpy.data.materials:
        if m.node_tree and m.node_tree.nodes.get("ProfMap"):
            mr = m.node_tree.nodes["ProfMap"]; mr.inputs['From Min'].default_value = fmin; mr.inputs['From Max'].default_value = fmax
            mr.inputs['To Max'].default_value = ESCURO


OUT = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12h/lowpoly_tex/brutos/"; os.makedirs(OUT, exist_ok=True)
for f in os.listdir(OUT): os.remove(OUT + f)
P = {"Arbusto_A": (0.75, 0.35, 15, 70), "Arbusto_B": (0.85, 0.35, 15, 70), "Vinca_vermelha": (0.5, 0.22, 35, 80),
     "Vinca_rosa": (0.5, 0.22, 35, 80), "Vinca_branca": (0.5, 0.22, 35, 80)}
for n, (size, slab, el_lado, el_topo) in P.items():
    ESCURO = ESCURO_P[n]
    prof(0.97, 1.0 + slab)
    o = bpy.data.objects[n + "_LOD0"]
    for ob in bpy.data.objects:
        if ob.type == 'MESH': ob.hide_render = (ob != o)
    mw = o.matrix_world; inv = mw.inverted()
    bb = [mw @ Vector(c) for c in o.bound_box]; ctr = sum(bb, Vector()) / 8
    dirs = [(az, el_lado) for az in (0, 60, 120, 180, 240, 300)] + [(30, el_topo), (210, el_topo), (120, (el_lado + el_topo) / 2)]
    for k, (az, el) in enumerate(dirs):
        hit = None
        for daz in (0, 15, -15, 30, -30):
            for dz in (0, -0.1, 0.1):
                a, e = math.radians(az + daz), math.radians(el)
                out = Vector((math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e))); d = -out
                ok, loc, nor, idx = o.ray_cast(inv @ (ctr + Vector((0, 0, dz)) + out * 5), (inv.to_3x3() @ d).normalized())
                if ok: hit = (mw @ loc, d); break
            if hit: break
        if not hit: continue
        p, d = hit
        cam.location = p - d * 1.0; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        cd.type = 'ORTHO'; cd.ortho_scale = size; cd.clip_start = 0.92; cd.clip_end = 1.0 + slab
        sc.camera = cam
        bpy.ops.render.render(); bpy.data.images['Render Result'].save_render(OUT + f"{n}_{'t' if el == el_topo else 'l'}{k}.png")
prof(1e4, 1e4 + 1)
for ob in bpy.data.objects:
    if ob.type == 'MESH': ob.hide_render = False
for e in ESCONDER:
    if e: e.hide_render = False
N = len(os.listdir(OUT))
