import bpy, numpy as np, math
G=bpy.data.objects["Genies"]; C0=bpy.data.objects["Default"]; ad=G.animation_data; act=ad.action
GEN="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/encolher_medo.py"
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
def medir():
    ev=C0.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); C=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",C); C=C.reshape(-1,3); ev.to_mesh_clear()
    r=np.linalg.norm(C[ED[:,0]]-C[ED[:,1]],axis=1)[OK]/L0[OK]
    return int((r[RE[OK]=="ombro D"]>1.5).sum()), int((r[RE[OK]=="ombro E"]>1.5).sum()), round(float(r[RE[OK]=="ombro D"].max()),2)
VAR=globals().get("VAR_",[{}])
for v in VAR:
    g={"__name__":"__fila__","bpy":bpy,"PROVA":True}; g.update(v)
    try: exec(compile(open(GEN,encoding="utf-8").read(),GEN,"exec"),g)
    except SystemExit: pass
    res=[]
    for fr in globals().get("FRS_",(30,60)):
        g["pose"](fr); m=g["BIO"].medir(); res.append((fr,medir(),round(m["Right_ombro_flex"]),round(m["Right_ombro_abd"]),"pen",round((g["penetracao"]("Left")-g["FOLGA"])*1000,1),round((g["penetracao"]("Right")-g["FOLGA"])*1000,1)))
    print(v,res)
ad.action=act
