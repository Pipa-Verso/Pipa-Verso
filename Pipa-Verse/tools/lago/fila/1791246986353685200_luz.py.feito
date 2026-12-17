import bpy, math
sc = bpy.context.scene
if not bpy.data.objects.get("Sol_foto"):
    ld = bpy.data.lights.new("Sol_foto", 'SUN'); ld.energy = 4.0; ld.angle = math.radians(2)
    o = bpy.data.objects.new("Sol_foto", ld); sc.collection.objects.link(o); o.rotation_euler = (math.radians(50), 0, math.radians(35))
w = sc.world or bpy.data.worlds.new("Ceu"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.45, 0.62, 0.9, 1); bg.inputs[1].default_value = 1.0
sc.view_settings.view_transform = 'AgX'
# o que e a mancha clara no meio do lago?
import mathutils
for o in bpy.data.objects:
    if o.type != 'MESH': continue
    for v in o.data.vertices[:0]: pass
bvh_hits = []
for o in [bpy.data.objects[n] for n in ("Chao_lago_margem", "Chao_lago", "Pedras_lago", "Lago_agua")]:
    from mathutils.bvhtree import BVHTree
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); t = BVHTree.FromBMesh(bm); bm.free()
    h = t.ray_cast(mathutils.Vector((-112, -232, 50)), mathutils.Vector((0, 0, -1)), 200)
    bvh_hits.append((o.name, None if h[0] is None else round(h[0].z, 2)))
print("luz ok; raios no centro do lago:", bvh_hits)
