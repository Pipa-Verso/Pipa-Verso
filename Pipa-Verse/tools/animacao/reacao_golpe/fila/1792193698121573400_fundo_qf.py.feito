ACAO="queda_ko_frente"; QS=(19,20,21,22,26,27,28)
import bpy, numpy as np
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; G.animation_data.action=bpy.data.actions[ACAO]; C=bpy.data.objects["Default"]
GRP={g.index:g.name for g in C.vertex_groups}; DONO=[GRP[max(v.groups,key=lambda x:x.weight).group] if v.groups else "" for v in C.data.vertices]
Z0=G.matrix_world.translation.z; M=np.array(C.matrix_world)
for f in QS:
    sc.frame_set(f); dg=bpy.context.evaluated_depsgraph_get(); ev=C.evaluated_get(dg); me=ev.to_mesh()
    a=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",a); ev.to_mesh_clear(); a=a.reshape(-1,3)@M[:3,:3].T+M[:3,3]
    o=np.argsort(a[:,2])[:4]; print(f, [(DONO[i], round(float(a[i,2]-Z0)*1000,1)) for i in o])
