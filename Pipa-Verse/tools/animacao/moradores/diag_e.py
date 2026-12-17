import bpy
from mathutils.bvhtree import BVHTree
G=bpy.data.objects["Genies"]; sc=bpy.context.scene; ad=G.animation_data; act=ad.action
ns={"__name__":"bio","bpy":bpy}; f="D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py"
exec(compile(open(f,encoding="utf-8").read(),"b","exec"),ns)
ad.action=None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update(); BIO=ns["Biomecanica"](G); ad.action=act
M=bpy.data.objects["Default"]; GRP={g.index:g.name for g in M.vertex_groups}
DONO=[GRP[max(v.groups,key=lambda x:x.weight).group] if v.groups else "" for v in M.data.vertices]
def parte(d):
    d=d.replace("Bind","")
    for l in ("Left","Right"):
        if d.startswith((l+"Arm",l+"ForeArm",l+"Hand")): return l
    return None
for fr in (8,20,40,60,62,75):
    sc.frame_set(fr); bpy.context.view_layer.update(); m=BIO.medir()
    dg=bpy.context.evaluated_depsgraph_get(); me=M.evaluated_get(dg).to_mesh(); W=M.matrix_world
    vs=[W@v.co for v in me.vertices]; M.evaluated_get(dg).to_mesh_clear()
    Lv=[(i,vs[i]) for i in range(len(vs)) if parte(DONO[i])=="Left"]; Rv=[(i,vs[i]) for i in range(len(vs)) if parte(DONO[i])=="Right"]
    best=(9,None,None)
    Rk=BVHTree.FromPoints([v for _,v in Rv]) if hasattr(BVHTree,"FromPoints") else None
    import mathutils.kdtree as kd
    t=kd.KDTree(len(Rv))
    for j,(i,v) in enumerate(Rv): t.insert(v,j)
    t.balance()
    for i,v in Lv:
        co,j,d=t.find(v)
        if d<best[0]: best=(d,DONO[i],DONO[Rv[j][0]])
    print(f"q{fr} ombroE flex {m['Left_ombro_flex']:.0f} abd {m.get('Left_ombro_abd',0):.0f} | ombroD flex {m['Right_ombro_flex']:.0f} abd {m.get('Right_ombro_abd',0):.0f} | cotE {m['Left_cotovelo_flex']:.0f} cotD {m['Right_cotovelo_flex']:.0f} | menor dist braçoE-braçoD {best[0]*1000:.1f} mm {best[1]} x {best[2]}")
print([k for k in m.keys() if 'ombro' in k or 'cotov' in k])
