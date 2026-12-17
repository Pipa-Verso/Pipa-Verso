# 18/10/2026: grama da mansão Praca_Casa2 quase preta no jogo. Causa: Material.006 usa oclusão (canal R ~13%) e a cor é
# verde-oliva escuro. A = como está no jogo (cor × oclusão, como o Unity faz) | B = corrigida (grama_verde.png, sem oclusão).
import bpy, os, math
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse"
GLB = os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "CasasNovas", "Praca_Casa2.glb")
NOVA = os.path.join(R, "tools", "casas_novas", "grama_mansao", "grama_verde.png")
DX = 45.0
bpy.ops.wm.read_homefile(use_empty=True)
cena = bpy.context.scene

def importar(nome, x):
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=GLB)
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(nome); cena.collection.children.link(col)
    for o in novos:
        for c in o.users_collection: c.objects.unlink(o)
        col.objects.link(o)
        if o.parent is None: o.location.x += x
    return novos

A = importar("A_como_no_jogo", 0)
matA = next(s.material for o in A if o.type == 'MESH' for s in o.material_slots if s.material and s.material.name.startswith("Material.006"))
B = importar("B_grama_verde", DX)
matB = matA.copy(); matB.name = "Grama_mansao_verde"
for o in B:
    if o.type == 'MESH':
        for s in o.material_slots:
            if s.material == matA: s.material = matB

def principled(m): return next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
# A: multiplica a cor pela oclusão (canal R da textura ORM), como o Unity mostra
nt = matA.node_tree; p = principled(matA)
cor = p.inputs['Base Color'].links[0].from_node
def origem_img(sock):
    n = sock.links[0].from_node
    while n.type != 'TEX_IMAGE': n = n.inputs[0].links[0].from_node
    return n
ormimg = origem_img(p.inputs['Roughness'])
print("orm", ormimg.image.name, "cor", cor.image.name)
sep2 = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(ormimg.outputs['Color'], sep2.inputs[0])
mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs['Factor'].default_value = 1
nt.links.new(cor.outputs['Color'], mix.inputs[6]); nt.links.new(sep2.outputs['Red'], mix.inputs[7]); nt.links.new(mix.outputs[2], p.inputs['Base Color'])
# B: textura nova, sem oclusão
pb = principled(matB); corB = pb.inputs['Base Color'].links[0].from_node
corB.image = bpy.data.images.load(NOVA)
print("A", matA.name, "B", matB.name, "img", corB.image.name)

cam = bpy.data.objects.new("CAM_foto", bpy.data.cameras.new("CAM_foto")); cena.collection.objects.link(cam); cena.camera = cam; cam.data.lens = 30
sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", 'SUN')); cena.collection.objects.link(sol); sol.rotation_euler = (math.radians(40), 0, math.radians(30)); sol.data.energy = 4
w = bpy.data.worlds.new("Mundo"); cena.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.6, 0.75, 0.95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.2
cena.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
cena.render.resolution_x, cena.render.resolution_y = 1800, 800
cena.view_settings.view_transform = 'Standard'
win = bpy.context.window_manager.windows[0]
area = max(win.screen.areas, key=lambda a: a.width * a.height); area.type = 'VIEW_3D'
reg = [r for r in area.regions if r.type == 'WINDOW'][0]
sp = area.spaces[0]; sp.shading.type = 'MATERIAL'
FOT = os.path.join(R, "tools", "casas_novas", "grama_mansao")
def foto(nome, pos, alvo):
    cam.location = pos; cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    cena.render.filepath = os.path.join(FOT, nome + ".png")
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=True, view_context=False)
import mathutils
mn = Vector((1e9,)*3); mx = Vector((-1e9,)*3)
for o in A:
    if o.type == 'MESH':
        for c in o.bound_box:
            v = o.matrix_world @ Vector(c); mn = Vector(map(min, mn, v)); mx = Vector(map(max, mx, v))
c = (mn + mx) / 2; c.x += DX / 2
print("caixa A", mn, mx)
foto("comparacao_alto", c + Vector((0, -70, 55)), c)
foto("comparacao_perto", c + Vector((0, -45, 14)), c + Vector((0, 0, -2)))
sp.region_3d.view_perspective = 'CAMERA'
