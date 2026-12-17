import bpy, collections
from mathutils.bvhtree import BVHTree
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; MESH=bpy.data.objects["Default"]
GRP={gg.index: gg.name for gg in MESH.vertex_groups}
DONO=[GRP[max(v.groups,key=lambda x:x.weight).group] if v.groups else "" for v in MESH.data.vertices]
TRONCO=("Hips","Spine","Neck","Head","LeftShoulder","RightShoulder","LeftUpLeg","RightUpLeg")
tro=set(i for i,d in enumerate(DONO) if d.startswith(TRONCO))
atual=G.animation_data.action
for nome in ("segurar_foto_APROVADA","segurar_pipa_APROVADA"):
    G.animation_data.action=bpy.data.actions[nome]; sc.frame_set(0); bpy.context.view_layer.update()
    dg=bpy.context.evaluated_depsgraph_get(); me=MESH.evaluated_get(dg).to_mesh(); V=[MESH.matrix_world@v.co for v in me.vertices]
    Bt=BVHTree.FromPolygons(V,[tuple(p.vertices) for p in me.polygons if all(i in tro for i in p.vertices)])
    c1=collections.Counter(); pr={}
    for i,d in enumerate(DONO):
        if not d.startswith(("Left","Right")) or not any(s in d for s in ("Hand","Arm")): continue
        loc,n,_,dd=Bt.find_nearest(V[i])
        if loc is not None and (V[i]-loc).dot(n)<0 and dd<0.02: c1[d]+=1; pr[d]=round(max(pr.get(d,0),dd)*1000,1)
    print(nome,c1,pr); MESH.evaluated_get(dg).to_mesh_clear()
G.animation_data.action=atual; sc.frame_set(0)
