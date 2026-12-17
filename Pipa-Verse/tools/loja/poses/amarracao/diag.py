import bpy, collections
from mathutils.bvhtree import BVHTree
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; MESH=bpy.data.objects["Default"]
sc.frame_set(0); bpy.context.view_layer.update()
GRP={gg.index: gg.name for gg in MESH.vertex_groups}
DONO=[GRP[max(v.groups,key=lambda x:x.weight).group] if v.groups else "" for v in MESH.data.vertices]
dg=bpy.context.evaluated_depsgraph_get(); me=MESH.evaluated_get(dg).to_mesh(); V=[MESH.matrix_world@v.co for v in me.vertices]
TRONCO=("Hips","Spine","Neck","Head","LeftShoulder","RightShoulder","LeftUpLeg","RightUpLeg")
tro=set(i for i,d in enumerate(DONO) if d.startswith(TRONCO))
Bt=BVHTree.FromPolygons(V,[tuple(p.vertices) for p in me.polygons if all(i in tro for i in p.vertices)])
f=bpy.data.objects["amarracao_feixe"]; e=f.evaluated_get(dg); m=e.to_mesh()
Bf=BVHTree.FromPolygons([f.matrix_world@v.co for v in m.vertices],[tuple(p.vertices) for p in m.polygons]); e.to_mesh_clear()
c1=collections.Counter(); c2=collections.Counter(); prof={}
for i,d in enumerate(DONO):
    if not d.startswith(("Left","Right")) or not any(s in d for s in ("Hand","Arm")): continue
    p=V[i]
    loc,n,_,dd=Bt.find_nearest(p)
    if loc is not None and (p-loc).dot(n)<0 and dd<0.02: c1[d]+=1; prof[d]=max(prof.get(d,0),dd)
    if "Hand" in d:
        loc,n,_,dd=Bf.find_nearest(p)
        if loc is not None and (p-loc).dot(n)<0 and dd<0.01: c2[d]+=1; prof["f"+d]=max(prof.get("f"+d,0),dd)
print("corpo:",c1); print("feixe:",c2); print({k:round(v*1000,1) for k,v in prof.items()})
MESH.evaluated_get(dg).to_mesh_clear()
import sys; sys.path.insert(0,"D:/Pipa Verse/Pipa-Verse/tools/animacao")
