import bpy, math
from mathutils import Vector as V
from mathutils.kdtree import KDTree
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene
arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.animation_data.action = bpy.data.actions["jg_encarar"]
ms = [o for o in col.all_objects if o.type == 'MESH']
print([ (o.name, len(o.data.vertices)) for o in ms])
sc.frame_set(0); bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
def pos(o):
    e = o.evaluated_get(dg); return [e.matrix_world @ v.co for v in e.data.vertices]
for o in ms:
    p0 = pos(o); kd = KDTree(len(p0))
    for i, p in enumerate(p0): kd.insert(p, i)
    kd.balance()
    # região do rosto: perto da mandíbula
    cj = MW @ arm.pose.bones["Jaw_M_042"].head
    par = []
    for i, p in enumerate(p0):
        if p.x > 0.004 and (p - cj).length < 0.12:
            q, j, d = kd.find(V((-p.x, p.y, p.z)))
            if d < 0.002: par.append((i, j))
    print(o.name, "pares", len(par))
    if not par: continue
    for f in (0, 28, 45, 60, 85):
        sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); p = pos(o)
        ds = [((p[i] - V((-p[j].x, p[j].y, p[j].z))).length, i) for i, j in par]
        ds.sort(reverse=True); m = sum(d for d, _ in ds) / len(ds)
        top = ds[0]; i = top[1]
        print(f"  q{f}: assim media {m*1000:.1f} mm, max {top[0]*1000:.1f} mm em {tuple(round(x,3) for x in p0[i])}")
P = arm.pose.bones
sc.frame_set(60); bpy.context.view_layer.update()
for n in ("Head_M_013", "Jaw_M_042", "UpLip_L_057", "UpLip_R_059", "FrontLipSide_L_061", "FrontLipSide_R_063", "Nose_M_0109"):
    M = MW @ P[n].matrix
    print(n, "cab", tuple(round(x,3) for x in M.translation), "X", tuple(round(x,2) for x in M.to_3x3().col[0].normalized()), "Y", tuple(round(x,2) for x in M.to_3x3().col[1].normalized()))
