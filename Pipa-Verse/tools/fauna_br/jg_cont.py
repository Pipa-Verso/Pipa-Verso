import bpy, math
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
OS = [pb.name for pb in arm.pose.bones if "_end" not in pb.name]
def pq(ac, f):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    return {n: (MW @ arm.pose.bones[n].matrix).to_quaternion() for n in OS}
def dif(a, b): return max((min(d, 360 - d), n) for n in a for d in [math.degrees(a[n].rotation_difference(b[n]).angle)])
for A, fa, B, fb in globals()["PARES"]:
    d, n = dif(pq(A, fa), pq(B, fb)); print(f"emenda {A} q{fa} → {B} q{fb}: {d:.1f}° {n}")
for ac in globals()["ACS"]:
    T = int(bpy.data.actions[ac].frame_end); prev = None; pior = (0, "", 0); zmin = (1, 0)
    for f in range(T + 1):
        q = pq(ac, f)
        me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); z = min((g.matrix_world @ v.co).z for v in me.vertices); g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
        if z < zmin[0]: zmin = (z, f)
        if prev:
            d, n = dif(prev, q)
            if d > pior[0]: pior = (d, n, f)
        prev = q
    print(f"{ac}: maior giro/quadro {pior[0]:.1f}° {pior[1]} q{pior[2]} | mais baixo {zmin[0]*1000:.1f} mm q{zmin[1]}")
