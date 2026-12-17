# Fotos da cena T5_Carreteis (render EEVEE em arquivo; não muda a cena mostrada na janela).
import bpy, math, mathutils, os
sc = bpy.data.scenes["T5_Carreteis"]
def obj(name, data):
    o = bpy.data.objects.get(name)
    if o is None: o = bpy.data.objects.new(name, data)
    if o.name not in sc.collection.objects: sc.collection.objects.link(o)
    return o
cam = obj("t5_cam", bpy.data.cameras.get("t5_cam") or bpy.data.cameras.new("t5_cam")); cam.data.lens = 50; cam.data.clip_start = 0.01
sc.camera = cam
l1 = obj("t5_sol", bpy.data.lights.get("t5_sol") or bpy.data.lights.new("t5_sol", 'SUN')); l1.data.energy = 3.5
l1.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))
l2 = obj("t5_area", bpy.data.lights.get("t5_area") or bpy.data.lights.new("t5_area", 'AREA')); l2.data.energy = 60; l2.data.size = 1
l2.location = (0.6, -0.6, 0.6); l2.rotation_euler = (-l2.location).to_track_quat('-Z', 'Y').to_euler()
if sc.world is None: sc.world = bpy.data.worlds.new("t5_mundo")
sc.world.use_nodes = True
bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.9, 0.87, 0.8, 1); bg.inputs[1].default_value = 0.8
sc.render.resolution_x = 1200; sc.render.resolution_y = 700
def foto(pos, alvo, arq):
    cam.location = pos
    cam.rotation_euler = (mathutils.Vector(alvo) - mathutils.Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = arq
    with bpy.context.temp_override(scene=sc):
        bpy.ops.render.render(write_still=True, scene=sc.name)
