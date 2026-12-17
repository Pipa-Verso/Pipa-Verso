# 17/10/2026: fotos das pipas realistas para o Eduardo aprovar (Eevee, luz de dia + parede de reboco atrás).
import bpy, math, os
from mathutils import Vector

FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/fotos"
os.makedirs(FOTOS, exist_ok=True)
sc = bpy.context.scene
for e in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try: sc.render.engine = e; break
    except Exception: pass
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
sc.view_settings.view_transform = 'AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'

# mundo: céu claro
w = bpy.data.worlds.get("Mundo_foto") or bpy.data.worlds.new("Mundo_foto"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes["Background"]; bg.inputs["Color"].default_value = (0.55, 0.68, 0.85, 1); bg.inputs["Strength"].default_value = 0.8

col = bpy.data.collections.get("Foto") or bpy.data.collections.new("Foto")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)

def luz(nome, tipo, pos, rot, energia, tam=1.0):
    d = bpy.data.lights.new(nome, tipo); d.energy = energia
    if tipo == 'AREA': d.size = tam
    o = bpy.data.objects.new(nome, d); col.objects.link(o); o.location = pos; o.rotation_euler = [math.radians(a) for a in rot]
    return o
sol = luz("Sol", 'SUN', (0, -3, 5), (50, 0, 25), 3.5)
sol.data.angle = math.radians(4)          # sol com borda macia (sem listras de sombra no papel)
try: sol.data.shadow_jitter = True
except Exception: pass
for nome in ("shadow_ray_count", "shadow_step_count"):
    try: setattr(sc.eevee, nome, 4)
    except Exception: pass
try: sc.eevee.use_shadow_jitter_viewport = True
except Exception: pass
luz("Preenche", 'AREA', (0, -2.5, 2.2), (80, 0, 0), 120, 3)

# parede de reboco 25 cm atrás das pipas (dá a sombra e mostra a transparência do papel)
bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0.35, 1.3), rotation=(math.radians(90), 0, 0))
p = bpy.context.object; p.name = "Parede_foto"; p.scale = (4, 3.2, 1)
for c in p.users_collection: c.objects.unlink(p)
col.objects.link(p)
m = bpy.data.materials.get("Parede_foto") or bpy.data.materials.new("Parede_foto"); m.use_nodes = True
m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.78, 0.74, 0.66, 1)
m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
p.data.materials.clear(); p.data.materials.append(m)

cd = bpy.data.cameras.new("Cam_foto"); cam = bpy.data.objects.new("Cam_foto", cd); col.objects.link(cam); sc.camera = cam

def foto(nome, pos, alvo, lente=50, dof=None):
    cam.location = Vector(pos)
    d = Vector(alvo) - cam.location
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    cd.lens = lente; cd.clip_start = 0.005
    cd.dof.use_dof = dof is not None
    if dof: cd.dof.focus_distance = d.length; cd.dof.aperture_fstop = dof
    sc.render.filepath = f"{FOTOS}/{nome}.png"
    # render pelo viewport (o render de verdade dentro do timer da fila sai em branco)
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'
                sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True
                sp.overlay.show_overlays = False
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    bpy.ops.render.opengl(write_still=True, view_context=True)
                break
    print("foto", nome)

foto("p1_tres_pipas", (0, -4.8, 1.45), (0, 0, 1.35), 40)
foto("p2_pipaA_perto", (-0.95, -0.85, 2.35), (-0.75, 0, 2.2), 50)
foto("p3_cruzamento_tras", (-0.70, 0.16, 2.36), (-0.75, 0, 2.32), 60, 4.0)
foto("p4_borda_aba_tras", (-0.80, 0.30, 2.05), (-0.88, 0, 2.2), 35)
foto("p7_papel_frente", (-0.66, -0.30, 2.30), (-0.75, 0, 2.28), 50)
foto("p5_rabiola", (-0.55, -0.55, 1.25), (-0.72, 0, 1.25), 50, 5.6)
foto("p6_rasgada", (0.95, -0.55, 2.1), (0.85, 0, 2.12), 55)
