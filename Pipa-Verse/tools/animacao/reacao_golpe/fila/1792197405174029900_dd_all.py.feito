ACOES=("queda_ko_frente","esquiva_tras","esquiva_esquerda","esquiva_direita","esquiva_longa","guarda_strafe_esquerda","guarda_strafe_direita","guarda_andar_tras","kb_guarda_APROVADA","reacao_empurrao_esquerda_APROVADA")
import bpy, math
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; W=G.matrix_world; G.animation_data.use_nla=False
def ang(l):
    pb=G.pose.bones[l+"ToeBase"]; f=(W@pb.head)-(W@G.pose.bones[l+"Foot"].head); t=(W@pb.tail)-(W@pb.head); return math.degrees(f.angle(t))
for pb in G.pose.bones: pb.matrix_basis.identity()
G.animation_data.action=None; bpy.context.view_layer.update(); R0={l:ang(l) for l in ("Left","Right")}
for a in ACOES:
    G.animation_data.action=bpy.data.actions[a]; m={"Left":(0,0),"Right":(0,0)}
    for f in range(int(bpy.data.actions[a].frame_range[1])+1):
        sc.frame_set(f)
        for l in m:
            v=abs(ang(l)-R0[l])
            if v>m[l][0]: m[l]=(round(v,1),f)
    print(a, "dobra máx dos dedos (graus, quadro):", m)
