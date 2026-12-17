# Fotografias das equipes campeãs para o Hall da Fama: cena 3D numa laje com as crianças (modelos de Npcs/), a bandeira
# da equipe e pipas no céu; render EEVEE. O desbotado por ano é aplicado depois, fora do Blender (desbotar_fotos.py).
import bpy, bmesh, os, math, random, glob
from mathutils import Vector

NPCS = r"D:\Pipa Verse\Pipa-Verse\Novos NPCs\_trabalho"   # modelos estáticos em pé (glb)
OUT = r"D:\Pipa Verse\Pipa-Verse\cenarios\hall\texturas"
PH = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\polyhaven"
CAMPEOES = [("Os Ventania", 1998, (0.9, 0.2, 0.2)), ("Linha Fina da Vila", 2003, (0.95, 0.8, 0.15)), ("Céu de Lata", 2007, (0.2, 0.5, 0.9)),
            ("Rabiola Brava", 2011, (0.3, 0.75, 0.35)), ("Linha de Frente", 2019, (0.12, 0.12, 0.15)), ("Linha de Frente", 2021, (0.12, 0.12, 0.15)),
            ("Linha de Frente", 2023, (0.12, 0.12, 0.15))]

bpy.ops.wm.read_homefile(use_empty=True)
cena = bpy.context.scene
for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
    try:
        cena.render.engine = eng; break
    except TypeError:
        pass
cena.render.resolution_x, cena.render.resolution_y = 900, 630
cena.view_settings.view_transform = "Standard"

# céu
w = bpy.data.worlds.new("Ceu"); cena.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.72, 0.95, 1); w.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN")); cena.collection.objects.link(sol)
sol.rotation_euler = (math.radians(50), 0, math.radians(30)); sol.data.energy = 3.5


def material(nome, cor, rug=0.7, tex=None, escala=4.0):
    m = bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug
    if tex and os.path.exists(os.path.join(PH, tex, "cor.jpg")):
        nt = m.node_tree; t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(PH, tex, "cor.jpg"))
        co = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (escala,) * 3
        nt.links.new(co.outputs["Generated"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    return m


def _obj(nome, faz):
    bm = bmesh.new(); faz(bm); me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(o); return o


def cubo(nome, c, s, m):
    o = _obj(nome, lambda bm: bmesh.ops.create_cube(bm, size=1.0)); o.location = c; o.scale = s; o.data.materials.append(m); return o


def plano(nome, tam, m):
    o = _obj(nome, lambda bm: bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=tam / 2)); o.data.materials.append(m); return o


# laje, mureta e caixa d'água ao fundo
cubo("Laje", (0, 0, -0.05), (14, 10, 0.1), material("Concreto", (0.62, 0.6, 0.57), 0.9, "painted_concrete"))
cubo("Mureta", (0, 2.2, 0.45), (14, 0.15, 0.9), material("Reboco", (0.85, 0.75, 0.6), 0.9, "painted_plaster_wall"))
cx_ = _obj("CaixaDagua", lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=0.6, radius2=0.6, depth=1.1)); cx_.location = (4.5, 3.4, 1.3); cx_.data.materials.append(material("Caixa", (0.15, 0.35, 0.75), 0.4))
# casas do morro ao fundo (blocos coloridos)
r0 = random.Random(5)
for k in range(14):
    h = r0.uniform(2.5, 6); x = -12 + k * 1.9
    cubo(f"Casa{k}", (x, r0.uniform(9, 14), h / 2 - 1.5), (1.8, 1.8, h), material(f"CasaC{k}", (r0.uniform(0.5, 0.95), r0.uniform(0.4, 0.85), r0.uniform(0.35, 0.8)), 0.9))

# elenco: importa cada modelo uma vez e normaliza a altura (crianças de 1,30 a 1,50 m)
elenco = []
for fbx in sorted(glob.glob(os.path.join(NPCS, "Menin*", "textured.glb"))):
    antes = set(bpy.data.objects)
    bpy.context.view_layer.objects.active = bpy.data.objects["Laje"]
    janela = bpy.context.window_manager.windows[0]
    area = next(a_ for a_ in janela.screen.areas if a_.type == "VIEW_3D") if any(a_.type == "VIEW_3D" for a_ in janela.screen.areas) else janela.screen.areas[0]
    with bpy.context.temp_override(window=janela, area=area, region=area.regions[-1], active_object=bpy.data.objects["Laje"]):
        bpy.ops.import_scene.gltf(filepath=fbx)
    novos = [o for o in bpy.data.objects if o not in antes]
    arm = next((o for o in novos if o.type == "ARMATURE"), None)
    raiz = arm or novos[0]
    meshes = [o for o in novos if o.type == "MESH"]
    bpy.context.view_layer.update()
    zs = [(o.matrix_world @ Vector(c)).z for o in meshes for c in o.bound_box]
    alt = max(zs) - min(zs)
    s = r0.uniform(1.30, 1.50) / max(alt, 1e-3)
    raiz.scale = raiz.scale * s
    elenco.append((raiz, novos))
print("elenco:", len(elenco))
cena.frame_set(1)

# bandeira (mastro + pano) e pipas no céu
mastro = cubo("Mastro", (0, 0, 1.3), (0.05, 0.05, 2.6), material("Bambu", (0.55, 0.4, 0.22)))
pano_m = material("Bandeira", (1, 0, 0), 0.8)
pano = plano("Bandeira", 1.0, pano_m); pano.location = (0.55, 0, 2.25); pano.scale = (1.0, 0.6, 1); pano.rotation_euler = (math.radians(90), 0, 0)
pipas = []
for k in range(4):
    p = plano(f"Pipa{k}", 0.6, material(f"Pipa{k}", (r0.random(), r0.random(), r0.random()), 0.6)); p.rotation_euler = (math.radians(90), math.radians(45), 0); pipas.append(p)

cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); cena.collection.objects.link(cam); cena.camera = cam
cam.data.lens = 35

for i, (nome, ano, cor) in enumerate(CAMPEOES):
    r = random.Random(100 + i)
    n = r.randint(4, 6)
    escolhidos = r.sample(range(len(elenco)), min(n, len(elenco)))
    for j, (raiz, novos) in enumerate(elenco):
        vis = j in escolhidos
        for o in novos:
            o.hide_render = not vis; o.hide_viewport = not vis
    larg = 0.7
    for k, j in enumerate(escolhidos):
        raiz, _ = elenco[j]
        raiz.location = ((k - (len(escolhidos) - 1) / 2) * larg, r.uniform(-0.15, 0.15), 0)
        raiz.rotation_euler = (raiz.rotation_euler.x, 0, math.radians(180 + r.uniform(-12, 12)))   # de frente para a câmera
    cena.frame_set(r.choice([1, 8, 14]))
    bx = ((len(escolhidos) // 2) - (len(escolhidos) - 1) / 2) * larg + 0.32
    mastro.location = (bx, 0.25, 1.3); pano.location = (bx + 0.55, 0.25, 2.25)
    pano_m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*cor, 1)
    for k, p in enumerate(pipas):
        p.location = (r.uniform(-4, 4), r.uniform(6, 10), r.uniform(4, 7))
    cam.location = (0, -5.2, 1.35); cam.rotation_euler = (math.radians(86), 0, 0)
    caminho = os.path.join(OUT, f"foto_{i}_cru.png")
    janela = bpy.context.window_manager.windows[0]
    area = next(a_ for a_ in janela.screen.areas if a_.type == "VIEW_3D")
    area.spaces.active.shading.type = "MATERIAL"
    area.spaces.active.overlay.show_overlays = False
    area.spaces.active.region_3d.view_perspective = "CAMERA"
    with bpy.context.temp_override(window=janela, area=area, region=[g for g in area.regions if g.type == "WINDOW"][0]):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(caminho)
    print("foto", i, nome, ano, "com", len(escolhidos), "crianças")
print("fotos ok")
