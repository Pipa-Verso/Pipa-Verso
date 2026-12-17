PARES=[("esquiva_esquerda",0,"kb_guarda_APROVADA",0),("esquiva_esquerda",30,"kb_guarda_APROVADA",0),("esquiva_direita",0,"kb_guarda_APROVADA",0),("esquiva_direita",30,"kb_guarda_APROVADA",0),("esquiva_longa",0,"kb_guarda_APROVADA",0),("guarda_andar_tras",0,"kb_guarda_APROVADA",0),("esquiva_tras",30,"kb_guarda_APROVADA",0),("guarda_strafe_esquerda",0,"kb_guarda_APROVADA",0)]
# Emenda entre ações: maior diferença (mm) das posições dos ossos (cabeça de cada osso no mundo) entre A[qa] e B[qb].
# Globais: PARES = [(acaoA, qa, acaoB, qb), ...]
import bpy
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; W = G.matrix_world
def foto(acao, q):
    ad.action = bpy.data.actions[acao]; sc.frame_set(q); bpy.context.view_layer.update()
    return {pb.name: (W @ pb.head).copy() for pb in G.pose.bones if not pb.name.endswith("Bind") or "Twist" in pb.name}
for a, qa, b, qb in PARES:
    A = foto(a, qa); Bp = foto(b, qb)
    d = sorted(((A[k] - Bp[k]).length, k) for k in A)
    print(f"emenda {a}[q{qa}] -> {b}[q{qb}]: pior {d[-1][0] * 1000:.1f} mm ({d[-1][1]}); média {sum(x for x, _ in d) / len(d) * 1000:.1f} mm")
