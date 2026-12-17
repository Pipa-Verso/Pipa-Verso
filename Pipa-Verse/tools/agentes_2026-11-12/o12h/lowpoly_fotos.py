# o12h 13/11/2026 — roda DENTRO do Blender (MCP): fotos do original (LOD0) e do low poly no mesmo ângulo e luz, de perto e a 8 m.
# Saída: tools/agentes_2026-11-12/o12h/fotos_lowpoly/<planta>_<dist>_<orig|lowpoly>.png
import bpy, math, os
from mathutils import Vector

sc = bpy.context.scene
OUT = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12h/fotos_lowpoly/"; os.makedirs(OUT, exist_ok=True)
sc.render.use_compositing = False
sc.render.resolution_x = 800; sc.render.resolution_y = 600
bg = sc.world.node_tree.nodes.get('Background'); bg.inputs[0].default_value = (0.75, 0.85, 1.0, 1); bg.inputs[1].default_value = 0.6
for m in bpy.data.materials:   # sem o escurecimento por profundidade (só para o recorte)
    if m.node_tree and m.node_tree.nodes.get("ProfMap"):
        mr = m.node_tree.nodes["ProfMap"]; mr.inputs['From Min'].default_value = 1e4; mr.inputs['From Max'].default_value = 1e4 + 1
cam = bpy.data.objects.get("CamComp")
cam.data.type = 'PERSP'; cam.data.lens = 35
PLANTAS = ["Arbusto_A", "Arbusto_B", "Vinca_vermelha", "Vinca_rosa", "Vinca_branca"]
DIST = {"perto": 1.0, "8m": 8.0}


def foto(obj, dist_fator, nome, ref):
    for ob in bpy.data.objects:
        if ob.type == 'MESH' and ob.name != "Chao": ob.hide_render = (ob != obj)
    desl = obj.location - ref.location   # enquadramento sempre pela caixa do ORIGINAL (mesmo ângulo nos dois)
    mw = ref.matrix_world; bb = [mw @ Vector(c) + desl for c in ref.bound_box]
    ctr = sum(bb, Vector()) / 8; hz = max(v.z for v in bb); larg = max(max(v.x for v in bb) - min(v.x for v in bb), hz)
    alvo = Vector((ctr.x, ctr.y, hz * 0.5))
    dist = larg * 1.6 if dist_fator <= 1.0 else dist_fator
    d = Vector((math.cos(math.radians(-60)), math.sin(math.radians(-60)), 0))
    cam.location = alvo + d * dist + Vector((0, 0, 1.6 - alvo.z))
    cam.rotation_euler = (alvo - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 35 if dist_fator <= 1.0 else 50
    sc.camera = cam
    bpy.ops.render.render(); bpy.data.images['Render Result'].save_render(OUT + nome)


FEITAS = []
for n in PLANTAS:
    for dn, dv in DIST.items():
        ref = bpy.data.objects[n + "_LOD0"]
        foto(ref, dv, f"{n}_{dn}_orig.png", ref)
        foto(bpy.data.objects[n + "_LowPoly"], dv, f"{n}_{dn}_lowpoly.png", ref)
        FEITAS.append(f"{n}_{dn}")
for ob in bpy.data.objects:
    if ob.type == 'MESH': ob.hide_render = False
