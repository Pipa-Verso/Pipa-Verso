ACOES=("esquiva_esquerda","esquiva_longa")
import bpy, numpy as np, math
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; C=bpy.data.objects["Default"]; M=np.array(C.matrix_world); Z0=G.matrix_world.translation.z
GRP={g.index:g.name for g in C.vertex_groups}; DONO=np.array([GRP[max(v.groups,key=lambda x:x.weight).group] if v.groups else "" for v in C.data.vertices])
for acao in ACOES:
    G.animation_data.action=bpy.data.actions[acao]; out=[]
    for f in range(int(bpy.data.actions[acao].frame_range[1])+1):
        sc.frame_set(f); dg=bpy.context.evaluated_depsgraph_get(); ev=C.evaluated_get(dg); me=ev.to_mesh(); a=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",a); ev.to_mesh_clear(); a=a.reshape(-1,3)@M[:3,:3].T+M[:3,3]
        t=a[np.char.startswith(DONO,"RightToeBase")][:,2].min()-Z0; p=a[np.char.startswith(DONO,"RightFoot")][:,2].min()-Z0
        W=G.matrix_world; s_=(W@G.pose.bones["RightFoot"].head)-(W@G.pose.bones["RightLeg"].head); fo=(W@G.pose.bones["RightToeBase"].head)-(W@G.pose.bones["RightFoot"].head)
        out.append(f"{f}:{t*1000:.0f}/{p*1000:.0f}")
    print(acao, " ".join(out))
