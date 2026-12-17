# Tarefa 9 (05/10/2026): na barbearia o avatar fica SENTADO na cadeira real (cadeira_barbeiro.gltf, 1,10 m, no ponto
# "cena" = centro da cadeira, frente = −Y do armature), com as MÃOS EM CIMA DOS BRAÇOS DA CADEIRA e os PÉS BALANÇANDO.
# Medidas da cadeira (medidas na malha): assento 0,607 m (de y −0,42 a +0,23), encosto em y ≈ 0,23, braços com topo ≈ 0,90
# em x ≈ ±0,37 (sobe para trás), parede interna dos braços em x ≈ ±0,29.
# Senta para a frente (joelhos na borda do assento, pernas penduradas), tronco reto; ciclo de 120 quadros (4 s) com as
# pernas balançando alternadas (3 balanços). Contato pela malha: glúteo no assento, mãos no topo dos braços; nada entra
# na cadeira nem no corpo. Gera a ação "barbearia_sentado".
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]
sc = bpy.context.scene
N = 120; BAL = 40                                    # 3 balanços por ciclo
ASSENTO = 0.607; BORDA_Y = -0.42                     # y (frente = −y) da borda da frente do assento
def W_(x, y, z): return O + Vector((x, y, 0)) + U * z  # coordenadas da cadeira (x esquerda do avatar = +L, y trás)
def fora_de(l): return L if l == "Left" else -L
# cadeira (para medir)
raiz = [o for o in bpy.data.collections["Barbearia"].objects if o.type == "EMPTY" and o.name.startswith("cadeira_barbeiro")][0]
for o in bpy.data.objects:
    if o.name == "cadeira_barbeiro" and o is not raiz: o.hide_set(True)
cad = [o for o in raiz.children_recursive if o.type == 'MESH']
cv, cf = [], []
for o in cad:
    b = len(cv); cv += [o.matrix_world @ v.co for v in o.data.vertices]; cf += [tuple(b + i for i in p.vertices) for p in o.data.polygons]
ARV_C = BVHTree.FromPolygons(cv, cf)
def topo_braco(x, y):
    h = ARV_C.ray_cast(W_(x, y, 2.0), Vector((0, 0, -1)), 3.0); return h[0].z if h[0] else 0.9
MESH = bpy.data.objects["Default"]
GRP = {gg.index: gg.name for gg in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
def malha():
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    vs = [MESH.matrix_world @ v.co for v in me.vertices]; MESH.evaluated_get(dg).to_mesh_clear(); return vs
ANG_MEIO, ANG_AMP, AVANCO_JOELHO, X_MAO, POLO_U = 24.0, 20.0, 0.04, 0.375, -0.3
import json as _j, os as _o
_PB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/barbearia_prm.json"
if _o.path.exists(_PB): globals().update(_j.load(open(_PB)))
if "QUADRIL_Y" not in globals(): QUADRIL_Y = BORDA_Y + 0.33 - globals().get("ADIANTA", 0.0)  # junta do quadril ~33 cm atrás da borda (depois do JSON: ADIANTA vale)
DZ = {}                                              # correção da altura do quadril (malha: glúteo encosta no assento)

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / BAL
    hz = 0.70 + DZ.get(fr, 0.0)
    Mh = Wm("Hips"); Mh.translation = Vector((O.x, O.y + QUADRIL_Y, 0)) + U * hz; setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-4)))                                   # pelve quase reta
    bal_t = 1.2 * math.sin(fase)                                                        # tronco acompanha um pouco o balanço
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians((globals().get("TRONCO", -2.0) + bal_t) / 3)))
    rotW("Head", Quaternion(EIXO, math.radians(globals().get("CABECA", -3.0))))   # 06/10: tronco reclina para o encosto, cabeça compensa
    # ---- pernas: coxa sobre o assento até a borda; canela pendurada balançando (pernas alternadas)
    for l, ph in (("Left", 0.0), ("Right", math.pi)):
        fora = fora_de(l); lat = 0.075 if l == "Left" else -0.075
        quadril = P(l + "UpLeg")
        joelho = Vector((quadril.x, O.y + BORDA_Y - AVANCO_JOELHO, ASSENTO + 0.06)) + fora * 0.02 * (1 if l == "Left" else 1)
        L1 = (P(l + "Leg") - P(l + "UpLeg")).length; L2 = (P(l + "Foot") - P(l + "Leg")).length
        d = (joelho - quadril); joelho = quadril + d.normalized() * L1
        ang = math.radians(ANG_MEIO + ANG_AMP * math.sin(fase + ph))                       # canela: + = pé para a frente
        canela = (-U * math.cos(ang) + F * math.sin(ang)).normalized()
        tornoz = joelho + canela * L2
        polo = joelho + F * 0.5
        ik2(l + "UpLeg", l + "Leg", l + "Foot", tornoz, polo)
        # pé solto: ponta um pouco para baixo, acompanha a canela
        c = (P(l + "Foot") - P(l + "Leg")).normalized()
        pe = Quaternion(EIXO, ang - math.radians(globals().get("PE_PLANTAR", 18.0))).to_matrix() @ RF[l]  # 06/10: acompanha a canela (+ang) e cai 18° (lei: ≤35°)
        Mf = Wm(l + "Foot"); Rn = pe.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    # ---- braços (06/10, pedido do Eduardo com fotos de referência): mãos espalmadas EM CIMA DAS COXAS, por baixo da capa,
    # cotovelos junto ao corpo; o topo da coxa é medido na malha (raio de cima para baixo) e a palma fica a ~4 mm dela.
    vs_c = malha(); me_c = MESH.data
    arv_c = BVHTree.FromPolygons(vs_c, [tuple(p.vertices) for p in me_c.polygons])
    def colocar(l, alvo, n, dedos):
        fora = fora_de(l); sh = P(l + "Arm"); polo = sh - F * 0.35 + fora * globals().get("COTOVELO_FORA", 0.20) - U * 0.2   # 0,12: antebraço raspava o tronco
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        Rm = quadro_mao(l, dedos, -n)                                                     # palma deitada na superfície da coxa
        def por():
            Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        por()
        for _ in range(2):                                                                # giro passa ao antebraço: pulso reto
            Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
            tw = 2 * math.atan2(q.y, q.w); eixo_a = (P(l + "Hand") - P(l + "ForeArm")).normalized()
            rotW(l + "ForeArm", Quaternion(eixo_a, tw)); por()
    apoio = {}
    for l in ("Left", "Right"):
        qd, jo = P(l + "UpLeg"), P(l + "Leg")
        ponto = qd.lerp(jo, globals().get("MAO_COXA", 0.55)) + fora_de(l) * globals().get("MAO_FORA", 0.035)   # 1 cm: polegares se cruzavam
        h = arv_c.ray_cast(ponto + U * 0.3, -U, 0.6)
        topo = h[0] if h[0] else ponto + U * 0.07; n = (h[1] if h[0] else U).normalized()
        if n.dot(U) < 0: n = -n
        dedos = (jo - qd); dedos = (dedos - n * dedos.dot(n)).normalized()
        alvo = topo + n * globals().get("MAO_DZ", 0.017) + F * 0.005 * math.sin(fase)
        apoio[l] = (alvo, n, dedos); colocar(l, alvo, n, dedos)
    # mede na malha: o ponto mais afundado de cada mão na coxa e levanta a mão esse tanto (+1 mm)
    vs_m = malha()
    for l in ("Left", "Right"):
        fundo = 0.0
        for i, d in enumerate(DONO):
            if not d.startswith(l + "Hand"): continue
            loc, nrm, _, dist = arv_c.find_nearest(vs_m[i])
            if loc is not None and dist < 0.04 and (vs_m[i] - loc).dot(nrm) < 0: fundo = max(fundo, dist)
        if fundo > 0.0005:
            alvo, n, dedos = apoio[l]; colocar(l, alvo + n * (fundo + 0.001), n, dedos)
    for l in ("Left", "Right"):
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, a in ((1, 8), (2, 12), (3, 8)):          # dedos quase retos sobre a coxa
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
        for k, a in zip((1, 2, 3), globals().get("POLEGAR", (8, 10, 10))):        # 06/10: polegar sobre a coxa, sem afundar
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
        upd()

if globals().get("SO_DEFINIR"): raise RuntimeError("SO_DEFINIR")
def glúteo_min():
    vs = malha(); hz = P("Hips").z
    zs = [v.z for i, v in enumerate(vs) if DONO[i].startswith(("Hips", "LeftUpLeg", "RightUpLeg")) and v.z < hz and abs((v - P("Hips")).dot(L)) < 0.12
          and (v - P("Hips")).dot(F) < 0.12]
    return min(zs)
# altura do quadril: o ponto mais baixo do glúteo fica 8 mm abaixo do assento (estofado afunda)
for volta in range(3):
    for fr in range(N):
        pose(fr); DZ[fr] = DZ.get(fr, 0.0) + (ASSENTO - 0.008) - glúteo_min()
    lista = [DZ[f] for f in range(N)]
    for f in range(N): DZ[f] = (lista[f - 1] + lista[f] + lista[(f + 1) % N]) / 3          # ciclo: sem tremor
NOME = "barbearia_sentado"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for fr in range(N):
    pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros; correção do quadril (cm):", round(min(DZ.values()) * 100, 1), "a", round(max(DZ.values()) * 100, 1))
