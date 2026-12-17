# Onça deitada DE LADO (vídeo do esturro 100–104 s): corpo rolado sobre o flanco, coluna em C, pernas estendidas relaxadas,
# rabo no chão, cabeça erguida virada. Pose por FK a partir do repouso; altura e pernas de baixo ajustadas pela malha.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Onca_rig"]; g = bpy.data.objects["Onca"]; sc = bpy.context.scene
X = Vector((1, 0, 0)); Y = Vector((0, 1, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
GR = {}
for v in g.data.vertices: GR.setdefault(dom(v), []).append(v.index)
def grupo(*pre): return [i for k, ids in GR.items() if k.startswith(pre) for i in ids]
TRONCO = grupo("pelve", "lombar", "torax", "axila", "escapula", "coxa", "pescoco")
def malha_min(ids):
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); z = min(me.vertices[i].co.z for i in ids)
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return z
LADO = globals().get("LADO", 1)            # 1 = deita sobre o lado DIREITO (barriga vira para a esquerda da câmera)
PR = dict(ROLL=70, DROP=0.30, CURVA=14, CAB_YAW=40, CAB_UP=0, PESC_UP=0,
          FE=(0, 0, 0), FD=(0, 0, 0), TE=(0, 0, 0), TD=(0, 0, 0), RABO=(0, 0, 0, 0, 0, 0))
PR.update(globals().get("PRM_L", {}))
def eul(v): return Quaternion(X, math.radians(v[0])) @ Quaternion(Y, math.radians(v[1])) @ Quaternion(Z, math.radians(v[2]))
def pose_lado(t=1.0, extra=None):
    """t 0..1 mistura do repouso para a pose deitada de lado (todas as rotações locais escaladas por t)."""
    P_ = dict(PR); P_.update(extra or {})
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update(); P = arm.pose.bones
    piv = Vector((0.0095, 0.05, 0.0))
    Rr = Quaternion(Y, math.radians(-LADO * P_["ROLL"] * t)).to_matrix().to_4x4()
    M = Matrix.Translation(Vector((0, 0, -P_["DROP"] * t))) @ Matrix.Translation(piv) @ Rr @ Matrix.Translation(-piv)
    P["pelve"].matrix = M @ REST["pelve"]; bpy.context.view_layer.update()
    k = lambda q: Quaternion((1, 0, 0, 0)).slerp(q, t)
    P["lombar"].rotation_quaternion = k(Quaternion(X, math.radians(P_["CURVA"])))
    P["torax"].rotation_quaternion = k(Quaternion(X, math.radians(P_["CURVA"] * 0.8)))
    P["pescoco"].rotation_quaternion = k(Quaternion(Z, math.radians(LADO * P_["CAB_YAW"] * 0.4)) @ Quaternion(X, math.radians(-P_["PESC_UP"])))
    P["cabeca"].rotation_quaternion = k(Quaternion(Z, math.radians(LADO * P_["CAB_YAW"] * 0.6)) @ Quaternion(X, math.radians(-P_["CAB_UP"])) @ Quaternion(Y, math.radians(LADO * P_.get("TORCE", 0))))
    perna = {"E": (P_["FE"], P_["TE"]), "D": (P_["FD"], P_["TD"])}
    for l in "ED":
        fr, tr = perna[l]
        P[f"braco.{l}"].rotation_quaternion = k(eul(fr)); P[f"antebraco.{l}"].rotation_quaternion = k(eul((P_.get('COT', -30), 0, 0))); P[f"mao.{l}"].rotation_quaternion = k(eul((P_.get('PUN', 25), 0, 0)))
        P[f"coxa.{l}"].rotation_quaternion = k(eul(tr)); P[f"perna.{l}"].rotation_quaternion = k(eul((P_.get('JOE', 15), 0, 0))); P[f"canela.{l}"].rotation_quaternion = k(eul((P_.get('JAR', -10), 0, 0)))
        if f"axila.{l}" in P: P[f"axila.{l}"].rotation_quaternion = Quaternion((1, 0, 0, 0)).slerp(P[f"braco.{l}"].rotation_quaternion, 0.5)
    if P_.get("CAB_MUNDO", True):   # cabeça erguida e de pé no mundo (independe do giro do corpo)
        def apontar(nome, cab, alvo):
            R0 = REST[nome].to_3x3(); d0 = (R0 @ Y).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
            M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
        bpy.context.view_layer.update()
        def dirE(el, yw): return Quaternion(Z, math.radians(yw)) @ Vector((0, -math.cos(math.radians(el)), math.sin(math.radians(el))))
        mix = lambda a, b: a.lerp(b, t)
        h0 = P["pescoco"].head.copy(); d_rest = (P["pescoco"].tail - h0).normalized()
        P["pescoco"].matrix = apontar("pescoco", h0, h0 + mix(d_rest, dirE(P_.get("PESC_EL", 30), P_.get("YAW_M", 25) * 0.5))); bpy.context.view_layer.update()
        h1 = P["cabeca"].head.copy(); d_rest = (P["cabeca"].tail - h1).normalized()
        P["cabeca"].matrix = apontar("cabeca", h1, h1 + mix(d_rest, dirE(P_.get("CAB_EL", -20), P_.get("YAW_M", 25)))); bpy.context.view_layer.update()
    for i in range(1, 7): P[f"rabo{i}"].rotation_quaternion = k(Quaternion(Z, math.radians(-LADO * P_["RABO"][i - 1] + P_.get("RBZ", 0) * [0.45, 0.25, 0.15, 0.1, 0.05, 0.0][i - 1])))
    bpy.context.view_layer.update()
if globals().get("SO_POSE", True):
    if globals().get("CALIBRA", False):
        for _ in range(10):   # corpo encosta no chão: tronco a 3 mm
            pose_lado(1.0); PR["DROP"] += malha_min(TRONCO) - 0.003
    if globals().get("CALIBRA", False):
        for _ in range(12):
            pose_lado(1.0); PR["RBZ"] = PR.get("RBZ", 0) + (malha_min(grupo("rabo")) - 0.003) * 120 * PR.get("SINAL_RB", 1)
    pose_lado(1.0)
    rel = {k: round(malha_min(grupo(k)) * 1000) for k in ("antebraco", "mao", "dedosf", "perna", "canela", "dedost", "rabo", "cabeca", "torax", "pelve")}
    print("DROP", round(PR["DROP"], 3), "RBZ", round(PR.get("RBZ", 0), 1), "| mín por grupo (mm):", rel)
    E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges]
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); import collections; c = collections.Counter(); mx = 0
    for a, b, l0 in E:
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0; mx = max(mx, r)
        if r > 1.5 or r < 0.6: c[dom(g.data.vertices[a])] += 1
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); print("ruins total", sum(c.values()), "máx", round(mx, 2), dict(c.most_common(8)))
