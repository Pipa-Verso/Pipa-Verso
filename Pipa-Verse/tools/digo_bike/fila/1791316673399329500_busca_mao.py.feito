# Quadro 0: dedos retos; desloca só a mão (acima/frente, perpendicular ao eixo da manopla) e mede a pele.
import bpy, math
from mathutils import Vector, Matrix
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]; BMX = bpy.data.objects["BMX_Azul"]; G = bpy.data.objects["Genies"]
sc = bpy.context.scene; sc.frame_set(0)
MAN = {"Left": Vector((0.206, -0.571, 0.920)), "Right": Vector((-0.201, -0.571, 0.921))}; R = 0.0216
E = (BMX.matrix_world.to_3x3() @ Vector((1, 0, 0))).normalized()
def de(p, c): v = p - c; return (v - E * v.dot(E)).length
gi = {g.index: g.name for g in C.vertex_groups}
def top(v): return gi[max(v.groups, key=lambda x: x.weight).group] if v.groups else ""
acao = N.animation_data.action; N.animation_data.action = None      # pose do quadro 0 fica, sem reavaliar
bpy.context.view_layer.update()
res = {}
for L in ("Left", "Right"):
    c = BMX.matrix_world @ MAN[L]
    dedos = {d: [v.index for v in C.data.vertices if top(v).startswith(f"{L}Hand{d}")] for d in ("Thumb", "Index", "Middle", "Ring", "Pinky")}
    palma = [v.index for v in C.data.vertices if top(v) == f"{L}Hand"]
    for n in [f"{L}Hand{d}{k}" for d in dedos for k in (1, 2, 3)]: N.pose.bones[n].matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    pb = N.pose.bones[f"{L}Hand"]; W = N.matrix_world
    # alinha a linha dos nós (indicador→mindinho) com o eixo da manopla, girando a mão em volta do nó do médio
    k = (W @ N.pose.bones[f"{L}HandPinky1"].head) - (W @ N.pose.bones[f"{L}HandIndex1"].head)
    alvo_k = E if k.dot(E) > 0 else -E
    q = k.rotation_difference(alvo_k); piv = W @ N.pose.bones[f"{L}HandMiddle1"].head
    Mw = W @ pb.matrix; Rw = q.to_matrix() @ Mw.to_3x3(); tw = piv + q.to_matrix() @ (Mw.translation - piv)
    Mn = Rw.to_4x4(); Mn.translation = tw; pb.matrix = W.inverted() @ Mn; bpy.context.view_layer.update()
    print(L, "giro de alinhamento %.1f°" % __import__("math").degrees(q.angle))
    M0 = pb.matrix.copy()
    no = W @ N.pose.bones[f"{L}HandMiddle1"].head; v = no - c; v -= E * v.dot(E); up = v.normalized(); fr = up.cross(E).normalized()
    if fr.dot((W @ N.pose.bones[f"{L}HandMiddle2"].head) - no) < 0: fr = -fr
    melhor = None
    for du in range(-16, 13, 2):
        for df in range(-24, 17, 2):
            M = M0.copy(); M.translation = M0.translation + W.inverted().to_3x3() @ (up * du / 1000 + fr * df / 1000); pb.matrix = M
            bpy.context.view_layer.update()
            dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); MW = C.matrix_world
            pm = min(de(MW @ me.vertices[i].co, c) for i in palma)
            dm = {d: min(de(MW @ me.vertices[i].co, c) for i in ix) for d, ix in dedos.items()}
            C.evaluated_get(dg).to_mesh_clear()
            if min([x for d, x in dm.items() if d != 'Thumb'] + [pm]) < R + 0.0005: continue
            gap = pm - R
            if melhor is None or gap < melhor[0]: melhor = (gap, du, df, {d: round((x - R) * 1000, 1) for d, x in dm.items()})
    pb.matrix = M0; bpy.context.view_layer.update()
    no_alt = (no - c).dot(up)
    res[L] = melhor
    print(L, "folga palma mm %.1f  du %d mm  df %d mm  folga dedos %s  | nó atual: alto %.1f mm" % (melhor[0] * 1000, melhor[1], melhor[2], melhor[3], no_alt * 1000))
N.animation_data.action = acao
