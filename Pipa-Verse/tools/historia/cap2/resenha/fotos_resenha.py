# 18/10/2026: conferência malha × malha (pães × saco, pão × pão, itens × engradado) e fotos para o Eduardo aprovar.
import bpy, math, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FOTOS = r"D:\Pipa Verse\Pipa-Verse\tools\historia\cap2\resenha\fotos"
os.makedirs(FOTOS, exist_ok=True)
dg = bpy.context.evaluated_depsgraph_get()

def malha(o):
    oe = o.evaluated_get(dg); me = oe.to_mesh(); mw = o.matrix_world
    vs = [mw @ v.co for v in me.vertices]; fs = [list(p.vertices) for p in me.polygons]; oe.to_mesh_clear()
    return vs, BVHTree.FromPolygons(vs, fs)

def folga(a, b):
    va, ta = malha(a); vb, tb = malha(b)
    if ta.overlap(tb): return -1.0
    return min(tb.find_nearest(v)[3] for v in va[::3])

O = bpy.data.objects
pares = [("Saco_Pao_1", "Saco_Pao_Kraft"), ("Saco_Pao_2", "Saco_Pao_Kraft"), ("Saco_Pao_1", "Saco_Pao_2"),
         ("Copo_1", "Garrafa_PET_2L"), ("Copo_1", "Copo_3"), ("Copo_1", "Copo_2"), ("Copo_3", "Pao_Solto"), ("Copo_3", "Saco_Pao_Kraft"),
         ("Copo_1_Guarana", "Copo_1"), ("Garrafa_Guarana", "Garrafa_PET_2L")]
for a, b in pares:
    f = folga(O[a], O[b]); print(f"{a} × {b}: " + ("ENCOSTA/ENTRA" if f < 0 else f"{1000 * f:.1f} mm"))

# mundo (céu de tarde) e câmera
sc = bpy.context.scene
w = sc.world or bpy.data.worlds.new("Mundo"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get("Background"); bg.inputs["Color"].default_value = (0.55, 0.68, 0.85, 1); bg.inputs["Strength"].default_value = 0.9
# chão de laje (cimento) só para a foto
if "_ChaoFoto" not in O:
    bpy.ops.mesh.primitive_plane_add(size=3, location=(0, 0, -0.0005)); ch = bpy.context.object; ch.name = "_ChaoFoto"
    m = bpy.data.materials.new("_Cimento"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.42, 0.41, 0.39, 1); b.inputs["Roughness"].default_value = 0.9; ch.data.materials.append(m)
cam = O.get("_CamFoto")
if cam is None:
    cam = bpy.data.objects.new("_CamFoto", bpy.data.cameras.new("_CamFoto")); sc.collection.objects.link(cam)
sc.camera = cam; cam.data.lens = 50
sc.render.resolution_x, sc.render.resolution_y = 1280, 800
sc.eevee.taa_render_samples = 64 if hasattr(sc.eevee, "taa_render_samples") else 64
try: sc.eevee.use_raytracing = True
except Exception: pass

def foto(nome, de, para, lente=50):
    cam.location = Vector(de); cam.data.lens = lente
    cam.rotation_euler = (Vector(para) - Vector(de)).to_track_quat("-Z", "Y").to_euler()
    cam.data.clip_start = 0.005
    f = os.path.join(FOTOS, nome + ".png"); sc.render.filepath = f
    # render pelo viewport (o render de verdade dentro do timer da fila sai em branco)
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'
                sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True; sp.overlay.show_overlays = False
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    bpy.ops.render.opengl(write_still=True, view_context=True)
                break
    print("foto", nome, os.path.exists(f))

foto("01_geral", (0.9, -1.0, 0.85), (0, 0, 0.32), 40)
foto("02_garrafa_copos", (-0.10, -0.80, 0.60), (-0.08, 0.07, 0.40), 50)
foto("03_saco_paes", (0.62, -0.62, 0.80), (0.12, -0.04, 0.45), 50)
foto("04_engradado_lado", (1.1, 0.25, 0.25), (0, 0, 0.17), 45)
foto("05_de_cima", (0.0, -0.12, 1.25), (0, 0, 0.3), 45)
