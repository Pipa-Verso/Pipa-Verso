# Tarefa 8 (05/10/2026): na loja de pipas o avatar SEGURA a pipa escolhida, em tamanho real (pipa de 60 cm, escolha do
# Eduardo). Pose: em pé, relaxado, segurando com as duas mãos pela vareta atravessada, pipa em pé na frente do corpo na
# altura da cintura (rosto livre). Ciclo de 2 s: respiração leve; a pipa balança um pouco junto com as mãos.
# Mesmo método das aprovadas: quadros calculados (IK + quadro da mão), pés no chão, corpo sólido (giro do cotovelo).
# Gera a ação "segurar_pipa" e o objeto "pipa_loja_ref" (a mesma malha da pipa do jogo, na escala de 60 cm) animado
# junto, para ver no Blender. A pipa do Unity usa o mesmo referencial (exportado em pipa_na_mao.json).
import bpy, bmesh, math, json
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
N = 60
ALT_PIPA = 0.60                      # a malha do jogo tem 1,0 de altura (bico +0,55, pé −0,45)
S = ALT_PIPA / 1.0
FRENTE = 0.175                       # plano da pipa encostado na frente do peito/barriga (m)
Z_CENTRO = 0.84                      # origem da malha da pipa (o bico fica em Z_CENTRO + 0,33, na altura do pescoço)
ROLO = 15.0                          # pipa inclinada no próprio plano (como na referência do Eduardo)
DEITA = 5.0                          # topo um pouco para trás, encostando no peito
PEGA = 0.215                         # mãos na vareta atravessada, a 21,5 cm do centro (a ponta está a 25,2)
HZ = 0.718; LAT_PE = 0.085
def fora_de(l): return L if l == "Left" else -L

def pipa_matriz(fr):
    """referencial da pipa no quadro fr (respira junto com o corpo): +Y da malha = cima, +Z da malha = para longe do avatar"""
    fase = 2 * math.pi * fr / N
    sobe = 0.006 * math.sin(fase); balanco = math.radians(1.6) * math.sin(fase + 0.6)
    eixo_x = -L; eixo_y = U; eixo_z = F                                   # malha: X para a esquerda de quem olha a pipa
    R = Matrix((eixo_x, eixo_y, eixo_z)).transposed()
    R = Quaternion(F, balanco + math.radians(ROLO)).to_matrix() @ Quaternion(L, math.radians(DEITA)).to_matrix() @ R
    M = R.to_4x4() @ Matrix.Scale(S, 4); M.translation = O + F * FRENTE + U * (Z_CENTRO + sobe - O.z)
    return M
def pega(l, fr):
    M = pipa_matriz(fr)
    lado = 1.0 if l == "Left" else -1.0
    return M @ Vector((-lado * PEGA / S, 0.08, 0.0))                       # vareta atravessada em y = 0,08 da malha

def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0

# ---- pega pela BORDA (referência do Eduardo): a borda da pipa entra no vão polegar-indicador; dedos dobrados por cima
# da FRENTE, polegar ATRÁS. Dedos apontam para a frente (a mesma direção do antebraço: pulso reto), palma virada para o
# miolo da pipa. Mão esquerda: borda de baixo do lado esquerdo; mão direita: borda de baixo do lado direito (apoia).
def eixos(Mp):
    R = Mp.to_3x3(); return [Vector(R.col[k]).normalized() for k in range(3)]
PONTA_E, PONTA_D, PE_, BICO = Vector((-.42, .08, 0)), Vector((.42, .08, 0)), Vector((0, -.45, 0)), Vector((0, .55, 0))
BORDA = {"Left": (PONTA_E, PE_, 0.30), "Right": (PONTA_D, PE_, 0.55)}     # (de, até, fração ao longo da aresta)
PRM = {"Left": dict(dn=-0.020, dz=-0.055, giro=0.0, curva=(55, 70, 45), pol=(15, 25, 25)),
       "Right": dict(dn=-0.020, dz=-0.055, giro=0.0, curva=(55, 70, 45), pol=(15, 25, 25))}
import os
_PB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/pega_borda.json"
if os.path.exists(_PB) and not globals().get("SO_DEFINIR"): PRM = json.load(open(_PB))
ARESTAS = {"de_baixo": (PONTA_D, PE_), "de_cima": (PONTA_D, BICO), "e_baixo": (PONTA_E, PE_), "e_cima": (PONTA_E, BICO)}
def borda(l, Mp, prm=None):
    a, b, t = BORDA[l]
    if prm and "aresta" in prm: a, b = ARESTAS[prm["aresta"]]; t = prm["t"]
    Xk, Yk, Zk = eixos(Mp)
    E = Mp @ a.lerp(b, t)
    tg = (Mp.to_3x3() @ (b - a)).normalized()
    centro = Mp @ Vector((0, 0.05, 0))
    n_in = (centro - E); n_in = (n_in - tg * n_in.dot(tg) - Zk * n_in.dot(Zk)).normalized()
    return E, tg, n_in, Zk
def colocar_mao(l, Mp, prm):
    E, tg, n_in, Zk = borda(l, Mp, prm)
    fora = fora_de(l); sh = P(l + "Arm")
    dedos = Zk.copy()                                                # dedos para a frente (direção do antebraço)
    if prm.get("incl"):                                              # mão deita sobre a frente da pipa (dedos abertos apoiados)
        dedos = Quaternion(tg, math.radians(prm["incl"]) * (1 if tg.cross(Zk).dot(n_in) > 0 else -1)) @ dedos
    alvo = E + n_in * prm["dn"] + Zk * prm["dz"]                     # punho atrás da pipa e para fora da borda
    eixo = (alvo - sh).normalized()
    polo0 = sh - U * 0.35 + fora * 0.20 - F * 0.10
    polo = sh + Quaternion(eixo, math.radians(prm["giro"])) @ (polo0 - sh)
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
    palma = (n_in - dedos * n_in.dot(dedos)).normalized()
    Rm = quadro_mao(l, dedos, palma)                                 # palma para o miolo da pipa
    def por_mao():
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    por_mao()
    # o giro da mão em volta do antebraço passa para o ANTEBRAÇO (pronação/supinação), o pulso fica reto
    for _ in range(2):
        Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
        tw = 2 * math.atan2(q.y, q.w)
        eixo_ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        rotW(l + "ForeArm", Quaternion(eixo_ante, tw)); por_mao()
    c1, c2, c3 = prm["curva"]
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, ang in ((1, c1), (2, c2), (3, c3)):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    pt = prm["pol"]
    pb = G.pose.bones[f"{l}HandThumb1"]; pb.rotation_mode = 'XYZ'
    pb.rotation_euler = tuple(math.radians(x) for x in (pt[0], prm.get("poly", 0), prm.get("polz", 0)))
    for k, ang in ((2, pt[1]), (3, pt[2])):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    upd()
def pulso(l):
    """(torção, dobra) do pulso em graus: rotação da mão relativa ao antebraço, separada em giro no eixo do osso e o resto"""
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); Rh = Wm(l + "Hand").to_3x3().normalized()
    q = (Rf.inverted() @ Rh).to_quaternion()
    tw = Quaternion((q.w, 0, q.y, 0)).normalized() if abs(q.w) + abs(q.y) > 1e-6 else Quaternion()
    sw = q @ tw.inverted()
    return abs(math.degrees(tw.angle if tw.angle <= math.pi else 2 * math.pi - tw.angle)), math.degrees(sw.angle if sw.angle <= math.pi else 2 * math.pi - sw.angle)
MESH = bpy.data.objects["Default"]
GRP = {gg.index: gg.name for gg in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
SAIL2 = [Vector((0, .55)), Vector((.42, .08)), Vector((0, -.45)), Vector((-.42, .08))]
def no_losango(x, y):
    sgn = None
    for a, b in zip(SAIL2, SAIL2[1:] + SAIL2[:1]):
        c = (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)
        if sgn is None: sgn = c > 0
        elif (c > 0) != sgn: return False
    return True
def contato(l, Mp):
    """(arestas da mão que ATRAVESSAM o papel, pontos de dedo na frente do papel, pontos do polegar atrás)"""
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world; inv = Mp.inverted()
    loc = {}
    for i, v in enumerate(me.vertices):
        if DONO[i].startswith(l + "Hand"): loc[i] = inv @ (W @ v.co)
    cruz = 0
    for e in me.edges:
        a, b = e.vertices
        if a in loc and b in loc:
            pa, pb_ = loc[a], loc[b]
            if (pa.z > 0) != (pb_.z > 0):
                t = pa.z / (pa.z - pb_.z); x = pa.x + (pb_.x - pa.x) * t; y = pa.y + (pb_.y - pa.y) * t
                if no_losango(x, y): cruz += 1
    frente = sum(1 for i, q in loc.items() if no_losango(q.x, q.y) and q.z > 0 and DONO[i].startswith(tuple(l + "Hand" + d for d in ("Index", "Middle", "Ring", "Pinky"))))
    atras = sum(1 for i, q in loc.items() if no_losango(q.x, q.y) and q.z < 0 and DONO[i].startswith(l + "HandThumb"))
    MESH.evaluated_get(dg).to_mesh_clear()
    return cruz, frente, atras

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-(1.2 + 0.6 * math.sin(fase)))))   # leve para a frente
    pass                                                                                                       # cabeça reta, olhando para a frente (referência)
    for l in ("Left", "Right"):
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.12
        b = O + F * (D_BOLA + (0.02 if l == "Left" else -0.03)) + L * (LAT_PE if l == "Left" else -LAT_PE) + U * 0.014
        p = 0.0; a = tornozelo_pitch(b, p)
        for _ in range(40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 18.0 or p >= 40: break
            p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    Mp = pipa_matriz(fr)
    for l in ("Left", "Right"): colocar_mao(l, Mp, PRM[l])
    return Mp

# ---- pipa de referência (mesma geometria do Pipa.ConstruirMalha, em metros, frente +Z)
def criar_pipa():
    velho = bpy.data.objects.get("pipa_loja_ref")
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    top, right, bottom, left, center = Vector((0, .55, 0)), Vector((.42, .08, 0)), Vector((0, -.45, 0)), Vector((-.42, .08, 0)), Vector((0, .08, .02))
    me = bpy.data.meshes.new("pipa_loja_ref")
    me.from_pydata([top, left, center, bottom, right], [], [(0, 1, 2), (1, 3, 2), (3, 4, 2), (4, 0, 2)])
    ob = bpy.data.objects.new("pipa_loja_ref", me); sc.collection.objects.link(ob)
    mat = bpy.data.materials.get("pipa_branca_ref") or bpy.data.materials.new("pipa_branca_ref"); mat.diffuse_color = (0.96, 0.95, 0.92, 1)
    me.materials.append(mat)
    for nome, esc, rot, pos in (("vareta_em_pe", (0.016, 0.5, 0.016), (0, 0, 0), (0, 0.05, 0)), ("vareta_deitada", (0.016, 0.42, 0.016), (0, 0, math.radians(90)), (0, 0.08, 0))):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=1.0, depth=2.0)   # cilindro do Unity: raio 0,5 e altura 2 em escala 1
        c = bpy.context.active_object; c.name = "pipa_loja_" + nome
        c.data.transform(Matrix.Rotation(math.radians(90), 4, 'X'))                 # eixo do cilindro em Y, como no Unity
        c.scale = (esc[0] * 0.5, esc[1], esc[2] * 0.5); c.rotation_euler = rot; c.location = pos
        c.parent = ob
        m2 = bpy.data.materials.get("vareta_ref") or bpy.data.materials.new("vareta_ref"); m2.diffuse_color = (0.54, 0.42, 0.27, 1)
        c.data.materials.append(m2)
    return ob
pipa = criar_pipa()
if globals().get("SO_DEFINIR"): raise RuntimeError("SO_DEFINIR")

NOME = "segurar_pipa"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
pipa.animation_data_clear()
rel = []
for fr in range(N):
    Mp = pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    pipa.matrix_world = Mp; pipa.keyframe_insert("location", frame=fr); pipa.keyframe_insert("rotation_euler", frame=fr); pipa.keyframe_insert("scale", frame=fr)
    # pipa no referencial do avatar (origem nos pés, x direita, y cima, z frente — o mesmo do pose_*.json)
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    R = Mo.inverted() @ Mp
    loc, q, s = R.decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)], esc=round(s.x, 5)))
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, altura_m=ALT_PIPA, quadros_pipa=rel), open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\pipa_na_mao.json", "w"))
print(NOME, N, "quadros; pipa", ALT_PIPA, "m")
