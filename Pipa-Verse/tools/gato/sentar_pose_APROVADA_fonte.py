# Pose sentada (s=1) por alvos: patas traseiras 11 cm à frente com a canela deitada; quadril em H (altura pelo traseiro da malha no chão);
# inclinação da pelve (ANG_P) e curva K (lombar e tórax) resolvidas para o ombro ficar em S, logo acima da pata da frente.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
PASSO_T = 0.05                  # quanto as patas traseiras avançam
S_ALVO = (-0.100, 0.196)
PASSO_F = 0.04                  # patas da frente recuam
INCL_CANELA = [0.10]            # inclinação da canela deitada (buscada pela malha)        # ombro (y, z) com a pata da frente plantada
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h, d.length
arm.animation_data.action = None
RABO_IDX = [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name.startswith("rabo") and x.weight > 0.5]
SR = set(RABO_IDX)
def _dom(v): return g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
TRAS_IDX = [v.index for v in g.data.vertices if v.index not in SR and not _dom(v).startswith(("dedos", "canela", "mao", "antebraco"))]   # corpo sem patas nem rabo
QC = (REST["coxa.E"].translation + REST["coxa.D"].translation) / 2      # centro dos quadris no repouso
def corpo(angp, k, hy, hz):
    """pelve girada angp em torno do centro dos quadris e levada a (hy, hz); lombar e tórax curvam k cada (graus, + = frente desce)"""
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    alvo = Vector((QC.x, hy, hz))
    Mp = Matrix.Translation(alvo) @ Quaternion(X, math.radians(-angp)).to_matrix().to_4x4() @ Matrix.Translation(-QC) @ REST["pelve"]
    P = arm.pose.bones; P["pelve"].matrix = Mp; bpy.context.view_layer.update()
    P["lombar"].rotation_quaternion = Quaternion(X, math.radians(-k)); P["torax"].rotation_quaternion = Quaternion(X, math.radians(-k))   # eixo X local = −X mundo
    bpy.context.view_layer.update()
    o = (P["escapula.E"].tail + P["escapula.D"].tail) / 2; return o
def pernas(s, passo=1.0, passos=None, ergue=None):
    P = arm.pose.bones; info = {}; passos = passos or {}; ergue = ergue or {}
    for l in "ED":
        ombro = P[f"escapula.{l}"].tail.copy(); recuo = Vector((0, PASSO_F * passos.get('F' + l, passo), ergue.get('F' + l, 0))); bola = REST[f"dedosf.{l}"].translation + recuo; punho = REST[f"mao.{l}"].translation + recuo
        cot, d = dois_ossos(ombro, punho, COMP[f"braco.{l}"], COMP[f"antebraco.{l}"], Vector((0, 1, 0))); info["F" + l] = d
        for nm, a, b in ((f"braco.{l}", ombro, cot), (f"antebraco.{l}", cot, punho), (f"mao.{l}", punho, bola)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Mdf = REST[f"dedosf.{l}"].copy(); Mdf.translation = bola; P[f"dedosf.{l}"].matrix = Mdf; bpy.context.view_layer.update()
        quad = P[f"coxa.{l}"].head.copy(); bolaT = REST[f"dedost.{l}"].translation + Vector((0, -PASSO_T * passos.get('T' + l, passo), ergue.get('T' + l, 0)))
        dmt0 = (REST[f"canela.{l}"].to_3x3() @ Vector((0, 1, 0))).normalized(); deitada = Vector((0, -1, -INCL_CANELA[0])).normalized()
        dmt = dmt0.lerp(deitada, ss(s)).normalized(); jar = bolaT - dmt * COMP[f"canela.{l}"]
        joe, dq = dois_ossos(quad, jar, COMP[f"coxa.{l}"], COMP[f"perna.{l}"], Vector((0, -1, 0.3)).normalized()); info["T" + l] = dq
        for nm, a, b in ((f"coxa.{l}", quad, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bolaT)):
            P[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        Md = REST[f"dedost.{l}"].copy(); Md.translation = bolaT; P[f"dedost.{l}"].matrix = Md; bpy.context.view_layer.update()
    return info
def cabeca_e_rabo(s, rabo=1.0):
    P = arm.pose.bones
    pc = P["pescoco"]; d = (REST["pescoco"].to_3x3() @ Vector((0, 1, 0))); pc.matrix = apontar("pescoco", pc.head.copy(), pc.head + d); bpy.context.view_layer.update()
    hc = P["cabeca"].head.copy(); Mh = REST["cabeca"].copy(); Mh.translation = hc; P["cabeca"].matrix = Mh; bpy.context.view_layer.update()
    # rabo em coordenadas do mundo: da pose de pé até deitado no chão enrolando para a direita (−x); nunca abaixo de RAIO
    RAIO = 0.012
    if "RAIOS" not in globals(): globals()["RAIOS"] = {j: 0.012 for j in range(1, 7)}   # ajustado pela malha em ajustar_rabo()
    for i in range(1, 7):
        nm = f"rabo{i}"; pb = P[nm]; cab = pb.head.copy(); L = COMP[nm]
        d_pe = (pb.matrix.to_3x3() @ Vector((0, 1, 0))).normalized()          # direção atual (herdada, pose de pé)
        rumo = math.radians(globals().get('CURVA_RABO', 25) * i * rabo * ss(s))                             # enrola junto com a descida: de trás (+y) para a direita (−x)
        hor = Vector((-math.sin(rumo), math.cos(rumo), 0))
        R_ = RAIOS[i]
        a = math.asin(max(0.0, min(1.0, (cab.z - R_) / L)))                  # desce até o chão
        d_chao = (hor * math.cos(a) - Vector((0, 0, 1)) * math.sin(a)).normalized()
        qd = d_pe.rotation_difference(d_chao); d = (Quaternion().slerp(qd, ss(s)) @ d_pe).normalized()
        if cab.z + d.z * L < R_:                                              # protege o chão no meio do caminho
            dz = (R_ - cab.z) / L; h = Vector((d.x, d.y, 0)).normalized() * math.sqrt(max(0, 1 - dz * dz)); d = (h + Vector((0, 0, dz))).normalized()
        pb.matrix = apontar(nm, cab, cab + d); bpy.context.view_layer.update()
def ajustar_rabo(s, rabo=1.0, voltas=4):
    """sobe/desce cada trecho do rabo até a pele dele ficar a 2 mm do chão (medido na malha)"""
    grupos = {j: [v.index for v in g.data.vertices if _dom(v) == f"rabo{j}" and v.co.y > 0.2] for j in range(2, 7)}
    for _ in range(voltas):
        dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
        mins = {j: min(me.vertices[i].co.z for i in ii) for j, ii in grupos.items() if ii}; g.evaluated_get(dg).to_mesh_clear()
        zmin = min(mins.values())                       # altura ÚNICA para todos os trechos: curva lisa
        for j in range(1, 7): RAIOS[j] = max(0.004, RAIOS[j] + (0.002 - zmin) * 0.8)
        cabeca_e_rabo(s, rabo)
    return mins
def malha_min(ids):
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); z = min(me.vertices[i].co.z for i in ids); g.evaluated_get(dg).to_mesh_clear(); return z
# busca: (angp, k) pelo ombro em S; hz pelo traseiro no chão
hy = QC.y - PASSO_T + 0.045; hz = 0.085; angp, k = 40.0, 10.0
for it in range(10):
    for j in range(25):   # Newton numérico 2x2 no ombro
        o = corpo(angp, k, hy, hz); e = Vector((o.y - S_ALVO[0], o.z - S_ALVO[1]))
        if e.length < 0.0005: break
        oa = corpo(angp + 0.5, k, hy, hz); ok_ = corpo(angp, k + 0.5, hy, hz)
        J = Matrix(((oa.y - o.y, ok_.y - o.y), (oa.z - o.z, ok_.z - o.z))) * 2.0
        try: dlt = J.inverted() @ e
        except ValueError: break
        angp -= dlt[0] * 0.8; k -= dlt[1] * 0.8; angp = max(0, min(85, angp)); k = max(-20, min(40, k))
    corpo(angp, k, hy, hz); pernas(1.0); cabeca_e_rabo(1.0)
    zt = malha_min(TRAS_IDX); dqj = min(info_["TE"], info_["TD"]) if (info_ := pernas(1.0)) else 1
    passo_z = -(zt - 0.002) * 0.9
    if dqj < 0.045: passo_z = max(passo_z, (0.045 - dqj) * 0.8)    # perna de trás não dobra mais que isso
    hz += passo_z
    if abs(passo_z) < 0.0004: break
CAN_IDX = [v.index for v in g.data.vertices if _dom(v).startswith("canela")]
for it in range(12):   # canela deitada: pele do jarrete a 1 mm do chão
    corpo(angp, k, hy, hz); pernas(1.0); zc = malha_min(CAN_IDX)
    if abs(zc - 0.001) < 0.0004: break
    INCL_CANELA[0] = max(0.0, INCL_CANELA[0] + (0.001 - zc) * 12)
o = corpo(angp, k, hy, hz); info = pernas(1.0); cabeca_e_rabo(1.0)
print("inclinação da canela deitada", round(INCL_CANELA[0], 3))
print(f"pelve {angp:.1f}° curva {k:.1f}°+{k:.1f}°; quadril y {hy:.3f} z {hz:.3f}; ombro ({o.y:.3f},{o.z:.3f}) alvo {S_ALVO}")
print("ombro→punho", {l: round(info['F' + l], 4) for l in 'ED'}, "alcance", round(COMP["braco.E"] + COMP["antebraco.E"], 4), "| quadril→jarrete", {l: round(info['T' + l], 4) for l in 'ED'}, "alcance", round(COMP["coxa.E"] + COMP["perna.E"], 4))
print("traseiro", round(malha_min(TRAS_IDX) * 1000, 1), "mm | rabo", round(malha_min(RABO_IDX) * 1000, 1), "mm | malha toda", round(malha_min(range(len(g.data.vertices))) * 1000, 1), "mm")
g["sentar"] = [angp, k, hy, hz]; g["incl_canela"] = INCL_CANELA[0]
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "rosto34", "tres4"):
    COL="Gato"; VISTA=v; NOME="sentado_" + v; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.35, 0.38)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
# quem entra no chão
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = {}
for v in g.data.vertices:
    z = me.vertices[v.index].co.z
    if z < 0 and v.groups:
        n = g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name; pior[n] = min(pior.get(n, 0), z)
g.evaluated_get(dg).to_mesh_clear(); print("abaixo do chão por osso (mm):", {k: round(v * 1000, 1) for k, v in pior.items()})
