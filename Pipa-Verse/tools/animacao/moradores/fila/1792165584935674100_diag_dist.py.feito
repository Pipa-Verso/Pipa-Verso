import bpy, numpy as np
G=bpy.data.objects["Genies"]; C0=bpy.data.objects["Default"]; sc=bpy.context.scene; ad=G.animation_data; act=ad.action
ad.action=None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
ev=C0.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); R0=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",R0); R0=R0.reshape(-1,3); ev.to_mesh_clear()
ED=np.empty(len(C0.data.edges)*2,dtype=np.int64); C0.data.edges.foreach_get("vertices",ED); ED=ED.reshape(-1,2)
GRP={g.index:g.name for g in C0.vertex_groups}; DONO=[GRP[max(v.groups,key=lambda x:x.weight).group] if v.groups else "" for v in C0.data.vertices]
def reg(n):
    n=n.replace("Bind","")
    for l,s in (("Left","E"),("Right","D")):
        if n.startswith((l+"Arm",l+"Shoulder")): return "ombro "+s
    return ""
RE=np.array([reg(d) for d in DONO])[ED[:,0]]; L0=np.linalg.norm(R0[ED[:,0]]-R0[ED[:,1]],axis=1); OK=L0>0.003
ad.action=act
out=[]
for fr in list(range(0,100,4))+[61,62,99]:
    sc.frame_set(fr); bpy.context.view_layer.update()
    ev=C0.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); C=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",C); C=C.reshape(-1,3); ev.to_mesh_clear()
    r=np.linalg.norm(C[ED[:,0]]-C[ED[:,1]],axis=1)[OK]/L0[OK]
    out.append((fr,int((r[RE[OK]=="ombro D"]>1.5).sum()),int((r[RE[OK]=="ombro E"]>1.5).sum())))
print(out)
for nm in ("reacao_levantar_APROVADA","kb_guarda_APROVADA"):
    ad.action=bpy.data.actions[nm]; a,b=map(int,ad.action.frame_range); res=[]
    for fr in range(a,b+1,3):
        sc.frame_set(fr); bpy.context.view_layer.update()
        ev=C0.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); C=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",C); C=C.reshape(-1,3); ev.to_mesh_clear()
        r=np.linalg.norm(C[ED[:,0]]-C[ED[:,1]],axis=1)[OK]/L0[OK]; res.append(int((r[RE[OK]=="ombro D"]>1.5).sum()))
    print(nm, "max ombro D", max(res), "ultimo", res[-1])
ad.action=act
