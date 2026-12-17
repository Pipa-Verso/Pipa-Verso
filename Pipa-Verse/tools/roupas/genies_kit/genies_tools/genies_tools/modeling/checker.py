import bpy
import bmesh
import mathutils


def check_material():
    mesh = [obj for obj in bpy.data.objects if obj.type == "MESH"][0]
    mesh_mtls = mesh.material_slots
    all_mtls = bpy.data.materials
    value = True
    if not len(mesh_mtls) == 1:
        for i, mtl in enumerate(mesh_mtls[1:]):
            bpy.context.object.active_material_index = i + 1
            bpy.ops.object.material_slot_remove()
            value = False
    for mtl in all_mtls:
        if not mtl.name == mesh_mtls[0].name:
            all_mtls.remove(mtl)
            value = False
    return value


def check_mesh_count():
    bpy.ops.object.select_by_type()
    if not len(bpy.context.selected_objects) == 1:
        bpy.ops.object.join()
        return False
    return True


def check_mesh_origin():
    mesh = [obj for obj in bpy.data.objects if obj.type == "MESH"][0]
    if not mesh.location == mathutils.Vector((0.0, 0.0, 0.0)):
        bpy.context.scene.cursor.location = mathutils.Vector((0.0, 0.0, 0.0))
        bpy.ops.object.select_by_type(extend=False, type='MESH')
        bpy.ops.object.origin_set(type='ORIGIN_CURSOR', center='MEDIAN')
        bpy.ops.object.select_all(action="DESELECT")
        return False
    return True


def check_mesh_smooth():
    mesh = [obj for obj in bpy.data.objects if obj.type == "MESH"][0]
    if [poly for poly in bpy.data.objects[mesh.name].data.polygons if not poly.use_smooth]:
        bpy.ops.object.select_by_type(extend=False, type='MESH')
        bpy.ops.object.shade_smooth()
        return False
    return True


def check_ngons():
    for mesh in [obj for obj in bpy.data.objects if obj.type == "MESH"]:
        ngons = [poly for poly in bpy.data.objects[mesh.name].data.polygons if len(poly.vertices) > 4]
        if ngons:
            return False
    return True


def check_non_manifold():
    bpy.ops.object.select_all(action="DESELECT")
    value = True
    for mesh in [mesh for mesh in bpy.data.objects if mesh.type == "MESH"]:
        bpy.data.objects[mesh.name].select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_mode(type='VERT')
        bpy.ops.mesh.select_all(action="DESELECT")
        bpy.ops.mesh.select_non_manifold()
        if [v for v in bpy.context.selected_objects[0].data.vertices if v.select]:
            bpy.ops.mesh.delete(type='FACE')
            bpy.ops.object.mode_set(mode='OBJECT')
            value = False
        bpy.ops.object.mode_set(mode='OBJECT')
    return value


def check_polycount(max_num=8000):
    tris = 0
    for mesh in [mesh for mesh in bpy.data.objects if mesh.type == "MESH"]:
        tris = sum([len(p.vertices) - 2 for p in mesh.data.polygons]) + tris
    if not max_num >= tris:
        return False
    return True


def check_uv_coords():
    mesh = [obj for obj in bpy.data.objects if obj.type == "MESH"][0]
    value = True
    for coord in [mesh.data.uv_layers.active.data[loop.index].uv for loop in [loop for loop in mesh.data.loops]]:
        if not coord.x > 0 or not coord.x < 1:
            value = False
            break
        if not coord.y > 0 or not coord.y < 1:
            value = False
            break
    if not value:
        fix_uvs(mesh)
    return value


def check_uv_name():
    mesh = [obj for obj in bpy.data.objects if obj.type == "MESH"][0]
    if not mesh.data.uv_layers[0].name == "map1":
        mesh.data.uv_layers[0].name = "map1"
        return False
    return True


def check_uv_number():
    mesh = [obj for obj in bpy.data.objects if obj.type == "MESH"][0]
    if not len(mesh.data.uv_layers) == 1:
        for uv in mesh.data.uv_layers[1:]:
            try:
                mesh.data.uv_layers.remove(uv)
            except RuntimeError:
                continue
        return False
    return True


def check_uv_overlap(mesh):
    # Ensure the object is a mesh
    if mesh.type != 'MESH':
        return False

    # Select the mesh object
    bpy.context.view_layer.objects.active = mesh
    mesh.select_set(True)

    # Get the active UV map (you may need to change this if you have multiple UV maps)
    uv_map = mesh.data.uv_layers.active.data

    # Create a set to store unique UV coordinates
    unique_uvs = set()

    # Check for overlapping UV faces
    overlapping_uvs = False
    for poly in mesh.data.polygons:
        # TODO: This part is throwing an error because loop is an integer that represents poly.loop_indices
        uv_indices = [loop.vert.index for loop in poly.loop_indices]
        uv_coordinates = [uv_map[index].uv for index in uv_indices]

        # Check if any of the UV coordinates are already in the set
        for uv in uv_coordinates:
            if uv in unique_uvs:
                overlapping_uvs = True
                break
            unique_uvs.add(uv)

        if overlapping_uvs:
            break
    """
        This works for overlapping UV verts but not for faces
        # Enter edit mode
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')

        # Create a BMesh
        bm = bmesh.from_edit_mesh(mesh.data)

        # Check for overlapping UVs
        overlapping_uvs = False
        for face in bm.faces:
            uv_set = set()
            for loop in face.loops:
                if loop.is_valid and loop.vert.index not in uv_set:
                    uv_set.add(loop.vert.index)
                else:
                    overlapping_uvs = True
                    break
            if overlapping_uvs:
                break

        # Clean up and exit edit mode
        bpy.ops.mesh.select_all(action='DESELECT')
        bpy.ops.object.mode_set(mode='OBJECT')

        print(f"Overlapping UV is: {overlapping_uvs}")
        return not overlapping_uvs"""
    print(f"Overlapping UV is: {overlapping_uvs}")
    return overlapping_uvs



def cleanup():
    bpy.ops.object.select_all(action="DESELECT")
    for mesh in [mesh for mesh in bpy.data.objects if mesh.type == "MESH"]:
        bpy.data.objects[mesh.name].select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_mode(type='VERT')
        bpy.ops.mesh.select_all()
        bpy.ops.mesh.delete_loose()
        bpy.ops.object.mode_set(mode='OBJECT')


def fix_uvs(mesh):
    bpy.data.objects[mesh.name].select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_mode(type='VERT')
    bpy.ops.mesh.select_all()
    bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0.001)
    bpy.ops.object.mode_set(mode='OBJECT')


def run():
    # 3D Viewport must be in Object mode
    if not bpy.context.object.mode == "OBJECT":
        bpy.ops.object.mode_set(mode='OBJECT')

    # Run functions that error out first
    error_log = []
    if not check_polycount():
        error_log.append("POLYCOUNT: Models must have fewer than 7,500 triangles")
    if not check_ngons():
        error_log.append("N-GONS: Make sure all polygons have 3 or 4 faces")
    if error_log:
        return "ERROR", error_log

    # The following functions will make changes, so we may want to save a new version to preserve user's settings?
    # model checks
    cleanup()
    fix_log = []
    if not check_non_manifold():
        fix_log.append("FACE: Non-manifold faces were removed")
    if not check_mesh_count():
        fix_log.append("OBJECT: multiple meshes combined into one object")
    if not check_mesh_origin():
        fix_log.append("ORIGIN: Mesh's pivot point was set to scene origin")
    if not check_material():
        fix_log.append("MATERIAL: extra materials were removed")
    if not check_mesh_smooth():
        fix_log.append("MESH: Mesh was smoothed")

    # UV checks
    if not check_uv_number():
        fix_log.append("UV: extra maps have been deleted")
    if not check_uv_name():
        fix_log.append("UV: map was renamed to 'map1'")
    if not check_uv_coords():
        fix_log.append("UV: shells were unwrapped to fit inside the first UDIM")
    return "SUCCESS", fix_log
