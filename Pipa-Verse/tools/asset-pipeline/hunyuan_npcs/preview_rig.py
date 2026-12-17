"""Renderiza conferencia do rig: frente/lado em repouso e numa pose de teste.

    blender -b --factory-startup --python preview_rig.py -- <saida.png> <NPC>.glb
"""
import sys
import math
import bpy
from mathutils import Vector, Euler

saida = sys.argv[sys.argv.index('--') + 1]
args = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
bpy.ops.import_scene.gltf(filepath=args[1])
cena = bpy.context.scene
rig = next(o for o in cena.objects if o.type == 'ARMATURE')
malha = next(o for o in cena.objects if o.type == 'MESH')
H = max((malha.matrix_world @ Vector(c)).z for c in malha.bound_box)
L = max(d for d in malha.dimensions)

cena.render.engine = 'CYCLES'
cena.cycles.samples = 12
cena.world = bpy.data.worlds.new('w')
cena.world.use_nodes = True
cena.world.node_tree.nodes['Background'].inputs[0].default_value = (0.9, 0.9, 0.9, 1)
cena.view_settings.view_transform = 'Standard'
cena.render.resolution_x, cena.render.resolution_y = 600, 700
cena.render.film_transparent = False
rig.show_in_front = True
rig.data.display_type = 'STICK'

cam_data = bpy.data.cameras.new('cam')
cam_data.type = 'ORTHO'
cam_data.ortho_scale = L * 1.15
cam = bpy.data.objects.new('cam', cam_data)
cena.collection.objects.link(cam)
cena.camera = cam

# (eixo global, graus) — independente do roll de cada osso
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
POSE_HUMANO = {
    'LeftUpperArm': (Y, 70), 'RightUpperArm': (Y, -70),
    'LeftLowerArm': (Z, 45), 'RightLowerArm': (Z, -45),
    'LeftUpperLeg': (X, 50), 'LeftLowerLeg': (X, -80),
    'Spine': (X, 10), 'Head': (Z, 25),
}
POSE_QUAD = {
    'FrontLeftUpperLeg': (X, 35), 'FrontLeftLowerLeg': (X, -60),
    'BackRightUpperLeg': (X, -35), 'Neck': (X, -20), 'Head': (X, 15),
    'Tail1': (Z, 35), 'Tail2': (Z, 25),
}


def posar(pose):
    from mathutils import Quaternion
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
        if pb.name in pose:
            eixo, graus = pose[pb.name]
            q = Quaternion(eixo, math.radians(graus))
            b = pb.bone.matrix_local.to_quaternion()
            pb.rotation_quaternion = b.inverted() @ q @ b
    bpy.context.view_layer.update()


def render(nome, direcao):
    centro = Vector((0, 0, H / 2))
    cam.location = centro + direcao * 5
    cam.rotation_euler = (centro - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cena.render.filepath = nome
    bpy.ops.render.render(write_still=True)


import os
base = os.path.splitext(saida)[0]
quad = 'Tail1' in rig.pose.bones
frente = Vector((0, -1, 0))
lado = Vector((1, 0, 0)) if not quad else Vector((1, 0, 0))
posar({})
render(base + '_a_frente.png', frente)
render(base + '_b_lado.png', lado)
posar(POSE_QUAD if quad else POSE_HUMANO)
render(base + '_c_pose_frente.png', frente)
render(base + '_d_pose_lado.png', lado)

if '--sair' in sys.argv:
    bpy.ops.wm.quit_blender()
