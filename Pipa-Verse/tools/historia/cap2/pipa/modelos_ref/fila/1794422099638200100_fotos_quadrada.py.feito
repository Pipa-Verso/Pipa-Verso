# 17/10/2026: fotos das pipas realistas para o Eduardo aprovar (Eevee, luz de dia + parede de reboco atrás).
import bpy, math, os
from mathutils import Vector

FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/fotos/quadrada_nova"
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


foto("q1_as_duas", (0, -3.4, 2.25), (0, 0, 2.2), 40)
foto("q2_A_frente", (-0.45, -1.7, 2.25), (-0.45, 0, 2.22), 45)
foto("q3_A_triangulo_aberto", (-0.42, -0.75, 2.48), (-0.45, 0, 2.47), 50)
foto("q4_A_costas_varetas", (-0.30, 0.30, 2.30), (-0.45, 0, 2.22), 28)
foto("q5_C_rasgada", (0.50, -0.85, 2.2), (0.45, 0, 2.17), 45)
foto("q6_C_rasgo_perto", (0.58, -0.40, 2.17), (0.55, 0, 2.15), 50)
