import bpy
import json
import math
import os
from mathutils import Quaternion, Vector


ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Cenario", "blender_revisao"))
RESOURCES = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Resources"))
VISUALS = os.path.join(RESOURCES, "Visuals")
os.makedirs(ROOT, exist_ok=True)
os.makedirs(VISUALS, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.actions):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)


def material(name, color, roughness=0.8):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    return mat


def mesh_object(name, vertices, faces, mat, smooth=False):
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if smooth:
        for polygon in mesh.polygons:
            polygon.use_smooth = True
    return obj


def create_leaf(name, base, tip, width, mat, curvature=0.035):
    start, end = Vector(base), Vector(tip)
    axis = end - start
    side = axis.cross(Vector((0.0, 1.0, 0.0)))
    if side.length < 0.05:
        side = axis.cross(Vector((1.0, 0.0, 0.0)))
    side.normalize()
    verts = []
    faces = []
    sections = 7
    for i in range(sections):
        t = i / (sections - 1)
        center = start.lerp(end, t) + Vector((0.0, math.sin(t * math.pi) * curvature, 0.0))
        half_width = width * math.sin(math.pi * t) ** 0.72
        depth = 0.018 * math.sin(math.pi * t)
        verts.extend((
            center - side * half_width,
            center + Vector((0.0, depth, 0.0)),
            center + side * half_width,
        ))
        if i:
            a = (i - 1) * 3
            b = i * 3
            faces.extend(((a, b, b + 1, a + 1), (a + 1, b + 1, b + 2, a + 2)))
    return mesh_object(name, verts, faces, mat, True)


def join_objects(name, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = name
    result.data.name = name + "Mesh"
    material_slot = result.data.materials[0]
    result.data.materials.clear()
    result.data.materials.append(material_slot)
    for polygon in result.data.polygons:
        polygon.material_index = 0
    return result


def create_plants():
    green = material("FolhaVerde", (0.12, 0.32, 0.11))
    green_light = material("FolhaClara", (0.2, 0.43, 0.16))
    palm_mat = material("PalmeiraVerde", (0.18, 0.38, 0.13))
    shrub_mat = material("ArbustoVerde", (0.14, 0.34, 0.12))

    broad = []
    for i in range(11):
        angle = math.tau * i / 11
        direction = Vector((math.cos(angle), 0.0, math.sin(angle)))
        broad.append(create_leaf(
            "Folha", (0, 0.0, 0), (direction.x * 0.44, 0.82 + (i % 3) * 0.11, direction.z * 0.44),
            0.105, green if i % 3 else green_light, 0.045))
    broad.append(create_leaf("FolhaCentral", (0, 0.0, 0), (0.05, 1.14, -0.03), 0.12, green_light))
    obj = join_objects("FoliageBush", broad)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "foliage_bush.blend"))
    export_fbx(obj, os.path.join(VISUALS, "foliage_bush.fbx"))

    clear_scene()
    palm_fronds = []
    for i in range(9):
        angle = math.tau * i / 9
        direction = Vector((math.cos(angle), 0.0, math.sin(angle)))
        base = Vector((0.0, 0.2, 0.0))
        end = Vector((direction.x * 0.83, 0.83 - (i % 3) * 0.12, direction.z * 0.83))
        palm_fronds.append(create_leaf("Fronda", base, end, 0.11, palm_mat, 0.08))
        for j in range(1, 6):
            t = j / 7
            center = base.lerp(end, t)
            for side_sign in (-1, 1):
                side = Vector((-direction.z, 0, direction.x)) * side_sign
                tip = center + side * (0.13 * math.sin(t * math.pi)) + Vector((0, -0.05, 0))
                palm_fronds.append(create_leaf("Folíolo", center, tip, 0.032, palm_mat, 0.008))
    obj = join_objects("FoliagePalm", palm_fronds)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "foliage_palm.blend"))
    export_fbx(obj, os.path.join(VISUALS, "foliage_palm.fbx"))

    clear_scene()
    shrub = []
    for i in range(12):
        angle = math.tau * i / 12
        center = (math.cos(angle) * 0.20, 0.26 + (i % 3) * 0.035, math.sin(angle) * 0.20)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.26, location=center)
        obj = bpy.context.object
        obj.name = "MassaFolhagem"
        obj.scale = (1.0, 0.8, 0.9)
        obj.data.materials.append(shrub_mat)
        for face in obj.data.polygons:
            face.use_smooth = True
        shrub.append(obj)
    obj = join_objects("FoliageShrub", shrub)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "foliage_shrub.blend"))
    export_fbx(obj, os.path.join(VISUALS, "foliage_shrub.fbx"))


def create_cape():
    black = material("TecidoPretoBarbeiro", (0.025, 0.025, 0.03), 0.95)
    vertices = []
    faces = []
    rings = [
        (0.88, 0.22, 0.20),
        (0.72, 0.30, 0.23),
        (0.40, 0.36, 0.28),
        (0.05, 0.44, 0.34),
        (-0.32, 0.53, 0.41),
        (-0.64, 0.58, 0.44),
    ]
    segments = 24
    for y, rx, rz in rings:
        for i in range(segments):
            angle = math.tau * i / segments
            vertices.append((math.cos(angle) * rx, y, math.sin(angle) * rz))
    for row in range(len(rings) - 1):
        for i in range(segments):
            a = row * segments + i
            b = row * segments + (i + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    faces.append(tuple((len(rings) - 1) * segments + i for i in range(segments)))
    obj = mesh_object("CapaBarbeiro", vertices, faces, black, True)
    bevel = obj.modifiers.new("BordaSuave", "BEVEL")
    bevel.width = 0.018
    bevel.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "barber_cape.blend"))
    export_fbx(obj, os.path.join(VISUALS, "barber_cape.fbx"))


def create_stair_preview():
    concrete = material("DegrausConcreto", (0.48, 0.43, 0.36))
    metal = material("CorrimaoMetal", (0.17, 0.18, 0.19), 0.38)
    treads = []
    count, rise, tread, width = 13, 0.165, 0.29, 1.05
    for i in range(count):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(i * tread, i * rise, 0))
        obj = bpy.context.object
        obj.name = "Degrau"
        obj.dimensions = (tread * 0.98, 0.055, width)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        obj.data.materials.append(concrete)
        bevel = obj.modifiers.new("BordasArredondadas", "BEVEL")
        bevel.width = 0.012
        bevel.segments = 2
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=bevel.name)
        treads.append(obj)
    direction = Vector((count * tread, count * rise, 0))
    direction.normalize()
    for side in (-1, 1):
        z = side * (width / 2 + 0.07)
        for i in range(0, count, 3):
            start = Vector((i * tread, i * rise, z))
            end = start + Vector((0, 0.9, 0))
            create_bar("PosteCorrimao", start, end, 0.028, metal)
        start = Vector((0, 0.9, z))
        end = Vector((count * tread, count * rise + 0.9, z))
        create_bar("Corrimao", start, end, 0.04, metal)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "stair_reference.blend"))


def create_bar(name, start, end, radius, mat):
    start, end = Vector(start), Vector(end)
    axis = end - start
    midpoint = (start + end) * 0.5
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=radius, depth=axis.length, location=midpoint)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(axis.normalized())
    obj.data.materials.append(mat)
    bevel = obj.modifiers.new("BordaSuave", "BEVEL")
    bevel.width = radius * 0.25
    bevel.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    return obj


def export_fbx(obj, path):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False,
        bake_anim=False, path_mode="COPY")


def improve_stair_pose(filename):
    path = os.path.join(RESOURCES, filename)
    with open(path, "r", encoding="utf-8") as file:
        data = json.load(file)
    bones = data["ossos"]
    count = len(bones)
    frame_count = data["quadros"]
    arm_tracks = {"LeftArm": 0.72, "LeftForeArm": 0.38, "RightArm": 0.72, "RightForeArm": 0.38}
    if data.get("blender_pose_version") != 1:
        for frame in range(frame_count):
            phase = math.tau * frame / frame_count
            for bone, amplitude in arm_tracks.items():
                i = bones.index(bone)
                offset = (frame * count + i) * 4
                current = Quaternion((
                    data["rot"][offset + 3],
                    data["rot"][offset],
                    data["rot"][offset + 1],
                    data["rot"][offset + 2]))
                side = -1.0 if bone.startswith("Left") else 1.0
                phase_offset = 0.0 if bone.startswith("Left") else math.pi
                reach = math.sin(phase + phase_offset)
                delta = Quaternion((1.0, 0.0, 0.0), amplitude * reach * side)
                adjusted = delta @ current
                adjusted.normalize()
                data["rot"][offset:offset + 4] = [
                    adjusted.x, adjusted.y, adjusted.z, adjusted.w]
        data["blender_pose_version"] = 1

    bpy.ops.object.select_all(action="DESELECT")
    armature_data = bpy.data.armatures.new("RigEscada")
    rig = bpy.data.objects.new("RigEscada", armature_data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = {}
    for i, name in enumerate(bones):
        bone = armature_data.edit_bones.new(name)
        bone.head = (0.0, i * 0.02, 0.0)
        bone.tail = (0.0, i * 0.02 + 0.1, 0.0)
        edit_bones[name] = bone
    bpy.ops.object.mode_set(mode="OBJECT")
    rig.animation_data_create()
    action = bpy.data.actions.new(filename.replace(".json", ""))
    rig.animation_data.action = action
    for frame in range(frame_count):
        for i, name in enumerate(bones):
            if name not in arm_tracks:
                continue
            offset = (frame * count + i) * 4
            values = data["rot"][offset:offset + 4]
            rig.pose.bones[name].rotation_mode = "QUATERNION"
            rig.pose.bones[name].rotation_quaternion = (values[3], values[0], values[1], values[2])
            rig.pose.bones[name].keyframe_insert(data_path="rotation_quaternion", frame=frame + 1, group=name)
    action.frame_range = (1, frame_count)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, filename.replace(".json", ".blend")))
    with open(path, "w", encoding="utf-8", newline="\n") as file:
        json.dump(data, file, ensure_ascii=False, separators=(",", ":"))


clear_scene()
create_plants()
clear_scene()
create_cape()
clear_scene()
create_stair_preview()
for pose in (
    "pose_cmu_subir_escada.json",
    "pose_cmu_descer_escada.json",
    "pose_cmu_subir_escada_1466.json",
    "pose_cmu_descer_escada_1466.json",
):
    clear_scene()
    improve_stair_pose(pose)
