# Roda DENTRO do Blender visível (fila tools/campinho/fila_campinho.py).
# Monta o campinho da Vila: entorno exportado do Unity (contexto/contexto.obj, coords Blender = x,z,y do Unity),
# a grama com a textura do jogo (grama_cor.jpg, projeção de caixa 4 m, tinta _Cor) e as pinturas
# (campinho_pinturas.png) numa cópia da malha da grama 1,5 cm acima. Câmeras: Cam_Topo e Cam_Print.
import bpy, os, json, math
from mathutils import Vector

T = r"D:\Pipa Verse\Pipa-Verse\tools\campinho"
BLEND = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Campinho Vila\Campinho_Vila.blend"
M = json.load(open(os.path.join(T, "medidas.json"), encoding="utf-8"))
MATS = json.load(open(os.path.join(T, "contexto", "materiais.json"), encoding="utf-8"))
ALTURA_PINTURA = 0.015

# ---------- limpa a cena vazia de início
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
sc = bpy.context.scene
col_ctx = bpy.data.collections.get("Entorno_Unity") or bpy.data.collections.new("Entorno_Unity")
if col_ctx.name not in sc.collection.children: sc.collection.children.link(col_ctx)
col_campo = bpy.data.collections.get("Campinho") or bpy.data.collections.new("Campinho")
if col_campo.name not in sc.collection.children: sc.collection.children.link(col_campo)

# ---------- importa o entorno
antes = set(bpy.data.objects)
bpy.ops.wm.obj_import(filepath=os.path.join(T, "contexto", "contexto.obj"), forward_axis='Y', up_axis='Z')
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col_ctx.objects.link(o)


def mat_unity(mat):
    info = MATS.get(mat.name.split(".")[0]) or MATS.get(mat.name)
    if info is None: return
    mat.use_nodes = True
    nt = mat.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.9
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    cor = info["cor"]
    tex = info["tex"]
    if tex and os.path.exists(tex) and tex.lower().endswith((".png", ".jpg", ".jpeg", ".tga")):
        img = bpy.data.images.load(tex, check_existing=True)
        it = nt.nodes.new("ShaderNodeTexImage"); it.image = img
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
        mix.inputs[0].default_value = 1.0; mix.inputs[7].default_value = (*cor[:3], 1)
        nt.links.new(it.outputs[0], mix.inputs[6]); nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        if info["metros"] > 0:   # triplanar do jogo = caixa em coordenada de mundo (objetos na origem)
            tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping")
            s = 1.0 / info["metros"]; mp.inputs["Scale"].default_value = (s, s, s)
            nt.links.new(tc.outputs["Object"], mp.inputs[0]); nt.links.new(mp.outputs[0], it.inputs[0])
            it.projection = 'BOX'; it.projection_blend = 0.25
    else:
        bsdf.inputs["Base Color"].default_value = (*cor[:3], 1)
    mat.diffuse_color = (*cor[:3], 1)


for m in {s.material for o in novos for s in o.material_slots if s.material}:
    mat_unity(m)

# ---------- pinturas: cópia da malha da grama do campinho, 1,5 cm acima, UV = retângulo da grama
grama = next(o for o in novos if "grama_obj12_dfc8bc" in o.name)
grama.name = "Grama_campinho"
pint = grama.copy(); pint.data = grama.data.copy(); pint.name = "Campinho_Pinturas"; pint.data.name = "Campinho_Pinturas"
col_campo.objects.link(pint)
for c in list(pint.users_collection):
    if c != col_campo: c.objects.unlink(pint)
gx0, gx1, gy0, gy1 = M["grama_rect"]
me = pint.data
for v in me.vertices: v.co.z += ALTURA_PINTURA
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
uv = me.uv_layers.new(name="UV_pinturas")
for lp in me.loops:
    co = me.vertices[lp.vertex_index].co
    uv.data[lp.index].uv = ((co.x - gx0) / (gx1 - gx0), (co.y - gy0) / (gy1 - gy0))
mp = bpy.data.materials.get("Campinho_Pinturas") or bpy.data.materials.new("Campinho_Pinturas")
mp.use_nodes = True; nt = mp.node_tree; nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
it = nt.nodes.new("ShaderNodeTexImage")
it.image = bpy.data.images.load(os.path.join(T, "campinho_pinturas.png"), check_existing=True)
it.interpolation = 'Linear'; it.extension = 'CLIP'
bsdf.inputs["Roughness"].default_value = 0.85
nt.links.new(it.outputs["Color"], bsdf.inputs["Base Color"]); nt.links.new(it.outputs["Alpha"], bsdf.inputs["Alpha"])
nt.links.new(bsdf.outputs[0], out.inputs[0])
try: mp.surface_render_method = 'BLENDED'
except Exception: mp.blend_method = 'BLEND'
pint.data.materials.clear(); pint.data.materials.append(mp)

# ---------- luz e céu parecidos com o jogo (dia)
w = sc.world or bpy.data.worlds.new("Mundo"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.72, 0.95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
sd = bpy.data.lights.new("Sol", 'SUN'); sd.energy = 3.5; sd.angle = math.radians(2)
sol = bpy.data.objects.new("Sol", sd); col_campo.objects.link(sol); sol.rotation_euler = (math.radians(40), 0, math.radians(35))

# ---------- câmeras
def camera(nome, pos, alvo=None, orto=None, lente=24):
    cd = bpy.data.cameras.new(nome); cam = bpy.data.objects.new(nome, cd); col_campo.objects.link(cam)
    cd.clip_start = 0.1; cd.clip_end = 2000
    cam.location = pos
    if orto:
        cd.type = 'ORTHO'; cd.ortho_scale = orto; cam.rotation_euler = (0, 0, 0)
    else:
        cd.lens = lente; cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    return cam

cx, cy = M["centro_unity"]
camera("Cam_Topo", (cx, cy, 60), orto=36)
cam_p = camera("Cam_Print", (cx + 31, cy - 2, 11), alvo=(cx - 2, cy, 3.0), lente=20)   # gols à esquerda/direita, como no print
sc.camera = cam_p
sc.render.resolution_x, sc.render.resolution_y = 1600, 900

# ---------- viewport: material preview pela câmera do print, verso escondido (igual ao Unity)
for win in bpy.context.window_manager.windows:
    for a in win.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active
            sp.shading.type = 'MATERIAL'; sp.shading.use_scene_world = True; sp.shading.use_scene_lights = True
            sp.shading.show_backface_culling = True
            sp.clip_end = 2000
            sp.region_3d.view_perspective = 'CAMERA'
            sp.overlay.show_overlays = False

os.makedirs(os.path.dirname(BLEND), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("objetos entorno", len(novos), "| pinturas verts", len(me.vertices), "| salvo", BLEND)
