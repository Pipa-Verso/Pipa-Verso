# Foto do emblema cromado (EEVEE, céu para o reflexo do cromo)
import bpy, math, os
from mathutils import Vector, Euler
sc = bpy.context.scene
em = bpy.data.objects["Emblema_Pipa"]
w = sc.world or bpy.data.worlds.new("Mundo")
sc.world = w
w.use_nodes = True
nt = w.node_tree
nt.nodes.clear()
sky = nt.nodes.new("ShaderNodeTexEnvironment")
sky.image = bpy.data.images.load(os.path.join(bpy.utils.system_resource("DATAFILES"), "studiolights", "world", "city.exr"), check_existing=True)
bg = nt.nodes.new("ShaderNodeBackground"); bg.inputs[1].default_value = 1.6
out = nt.nodes.new("ShaderNodeOutputWorld")
nt.links.new(sky.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], out.inputs[0])
# chão escuro para refletir
if "EP_fundo" not in bpy.data.objects:
    bpy.ops.mesh.primitive_plane_add(size=2, location=(0, 0.3, 0))
    f = bpy.context.active_object; f.name = "EP_fundo"
    f.rotation_euler = (math.radians(90), 0, 0)
    m = bpy.data.materials.new("EP_fundo_mat"); m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (0.02, 0.02, 0.025, 1); p.inputs["Roughness"].default_value = 0.5
    f.data.materials.append(m)
cam = bpy.data.objects.get("EP_cam")
if not cam:
    cam = bpy.data.objects.new("EP_cam", bpy.data.cameras.new("EP_cam"))
    sc.collection.objects.link(cam)
cam.data.lens = 85
bb = [em.matrix_world @ Vector(v) for v in em.bound_box]
c = sum(bb, Vector()) / 8
cam.location = c + Vector((0.12, -0.42, 0.10))
cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.camera = cam
sc.render.engine = "BLENDER_EEVEE"
sc.render.resolution_x = 1200; sc.render.resolution_y = 1200
sc.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\emblema_previa.png"
print("foto ok")
