# Casas novas (18/10/2026): conserta a versão de longe (_LOD1) da Praca_Casa1.
# A _LOD1 de 17/10 (Decimate COLLAPSE 0,2) criou "rampas" coloridas atrás das casas, vistas do alto no jogo.
# Lado a lado no Blender: A = perto (LOD0 do Unity) | B = longe atual | C = longe nova (planar + collapse leve).
import bpy, os, math, bmesh
from mathutils import Vector

R = r"D:\Pipa Verse\Pipa-Verse"
U = os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "CasasNovas")
FOTOS = os.path.join(R, "tools", "casas_novas", "fotos_lod")
os.makedirs(FOTOS, exist_ok=True)
DX = 22.0

bpy.ops.wm.read_homefile(use_empty=True)
cena = bpy.context.scene


def importar(arq, nome, x):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(U, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(nome); cena.collection.children.link(col)
    for o in novos:
        for c in o.users_collection: c.objects.unlink(o)
        col.objects.link(o)
    for o in novos:
        if o.parent is None: o.location.x += x
    return [o for o in novos if o.type == 'MESH']


def faces(obs):
    dg = bpy.context.evaluated_depsgraph_get()
    return sum(len(o.evaluated_get(dg).data.polygons) for o in obs)


A = importar("Praca_Casa1.glb", "A_perto", 0)
B = importar("Praca_Casa1_LOD1.glb", "B_longe_atual", DX)
C = importar("Praca_Casa1.glb", "C_longe_nova", 2 * DX)
for o in C:
    o.data = o.data.copy()
    if len(o.data.polygons) < 200: continue
    m1 = o.modifiers.new("plano", 'DECIMATE'); m1.decimate_type = 'DISSOLVE'; m1.angle_limit = math.radians(4)
    m1.delimit = {'MATERIAL', 'SEAM', 'UV'}
print("faces A", faces(A), "B", faces(B), "C", faces(C))

# câmera e luz para as fotos
cam = bpy.data.objects.get("CAM_foto") or bpy.data.objects.new("CAM_foto", bpy.data.cameras.new("CAM_foto"))
if cam.name not in cena.collection.objects: cena.collection.objects.link(cam)
cena.camera = cam; cam.data.lens = 35
sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", 'SUN')); cena.collection.objects.link(sol)
sol.rotation_euler = (math.radians(50), 0, math.radians(30))
cena.render.engine = 'BLENDER_WORKBENCH'
cena.display.shading.light = 'STUDIO'; cena.display.shading.color_type = 'TEXTURE'
cena.render.resolution_x, cena.render.resolution_y = 1600, 700
w = cena.world or bpy.data.worlds.new("Mundo"); cena.world = w


def foto(nome, pos, alvo):
    cam.location = pos
    cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    cena.render.filepath = os.path.join(FOTOS, nome + ".png")
    bpy.ops.render.opengl(write_still=True, view_context=False)


centro = Vector((DX, 0, 3))
foto("lod_frente_alto", centro + Vector((0, -55, 38)), centro)
foto("lod_fundos_alto", centro + Vector((0, 55, 38)), centro)
foto("lod_lado_alto", centro + Vector((60, -30, 40)), centro)
# vista do Blender na tela mostra as 3 lado a lado
for a in bpy.context.screen.areas:
    if a.type == 'VIEW_3D':
        a.spaces[0].shading.type = 'SOLID'; a.spaces[0].shading.color_type = 'TEXTURE'
        with bpy.context.temp_override(area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
            bpy.ops.view3d.view_all()
