import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
def bvh(o):
    dg=bpy.context.evaluated_depsgraph_get(); ev=o.evaluated_get(dg); me=ev.to_mesh()
    vs=[o.matrix_world@v.co for v in me.vertices]; ps=[list(p.vertices) for p in me.polygons]; ev.to_mesh_clear(); return BVHTree.FromPolygons(vs,ps)
def dentro(b,p):
    d=Vector((0.0123,0.0217,1.0)).normalized(); n=0; o=p.copy()
    for _ in range(60):
        h=b.ray_cast(o,d)
        if h[0] is None: break
        n+=1; o=h[0]+d*1e-5
    return n%2==1
L=bpy.data.objects["Lencol_Adulto"]; E=bpy.data.objects["Edredom_Adulto"]
be=bvh(E); dg=bpy.context.evaluated_depsgraph_get(); ev=L.evaluated_get(dg); me=ev.to_mesh()
for v in me.vertices:
    p=L.matrix_world@v.co
    if dentro(be,p):
        loc,nor,i,d=be.find_nearest(p); print("ponto",tuple(round(x,4) for x in p),"dist",round(d,4),"normal",tuple(round(x,2) for x in nor))
ev.to_mesh_clear()
print("mods lençol",[m.type for m in L.modifiers],"edredom",[m.type for m in E.modifiers])
