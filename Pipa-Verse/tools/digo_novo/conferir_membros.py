# LEI (CLAUDE.md item 4): NENHUM membro entra no corpo. Conferidor de MALHA em todos os quadros (17/10/2026, tropeço do Digo):
# vértices de cada região (pelos pesos dominantes) contra a SUPERFÍCIE de outra região (BVH da malha avaliada).
# Dentro = o vértice está atrás da face mais próxima (pela normal) — falha se a profundidade passar de 1 mm.
# Também mede a menor distância entre as superfícies (fora). Pares:
#  pernas (coxa/canela/pé de cada lado) × quadril/nádegas/tronco; perna esq × perna dir; braços/mãos × tronco/quadril/pernas.
import bpy, sys, importlib, math
import numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "digo_tropecar"); PASSO = globals().get("PASSO_Q", 1); AMOSTRA = globals().get("AMOSTRA", 2)
QS = globals().get("QS", None)
act = bpy.data.actions[ACAO]; n0, n1 = int(act.frame_range[0]), int(act.frame_range[1])
dom = L_._grupos()["dom"].astype(str)
me0 = M.data
polys = np.empty(len(me0.polygons) * 0, dtype=int)
faces = [tuple(p.vertices) for p in me0.polygons]
# repouso: distância de cada vértice às juntas (para ignorar a costura natural entre regiões vizinhas)
R.animation_data.action = None; zera(); bpy.context.view_layer.update()
co0, _ = malha_atual()
def perto_rest(junta, raio):
    j = np.array(cab_rest(junta)); return np.linalg.norm(co0 - j, axis=1) < raio


def reg(*nomes, prefixo=False):
    if prefixo: m = np.zeros(len(dom), bool); [m.__ior__(np.char.startswith(dom, n)) for n in nomes]; return m
    return np.isin(dom, nomes)


CORPO = reg("Hips", "Spine", "Spine1", "Spine2")
TRONCO_CAB = reg("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head")
PERNA = {L: reg(f"{L}UpLeg", f"{L}Leg", f"{L}Foot", f"{L}ToeBase") for L, _ in LADOS}
BAIXO = {L: reg(f"{L}Leg", f"{L}Foot", f"{L}ToeBase") for L, _ in LADOS}
ANTEBRACO_MAO = {L: reg(f"{L}ForeArm", f"{L}Hand", prefixo=True) for L, _ in LADOS}
BRACO_SUP = {L: reg(f"{L}Arm", f"{L}ArmTwist") for L, _ in LADOS}
COSTURA = {L: perto_rest(f"{L}UpLeg", 0.11) for L, _ in LADOS}           # coxa junto da virilha/quadril: costura de pele
AXILA = {L: perto_rest(f"{L}Arm", 0.09) for L, _ in LADOS}

PARES = []
for L, sx in LADOS:
    O = "Right" if L == "Left" else "Left"
    PARES.append((f"perna {L[0]} × quadril/tronco", PERNA[L] & ~COSTURA[L], CORPO))
    PARES.append((f"canela/pé {L[0]} × perna {O[0]}", BAIXO[L], PERNA[O]))
    PARES.append((f"coxa {L[0]} × coxa {O[0]}", reg(f"{L}UpLeg") & ~COSTURA[L], reg(f"{O}UpLeg")))
    PARES.append((f"antebraço/mão {L[0]} × tronco/quadril/pernas", ANTEBRACO_MAO[L], TRONCO_CAB | PERNA["Left"] | PERNA["Right"]))
    PARES.append((f"braço {L[0]} × tronco", BRACO_SUP[L] & ~AXILA[L], CORPO))


def faces_de(mask):
    return [f for f in faces if mask[f[0]] and mask[f[1]] and mask[f[2]]]


FACES = {}
for nome, a, b in PARES:
    k = id(b)
    if k not in FACES: FACES[k] = faces_de(b)
# referência: distância com sinal de cada vértice no REPOUSO (pele que já fica por baixo da roupa no repouso é camada, não colisão)
RAIO = 0.06


def medir(verts, bvh, idx):
    out = np.full(len(idx), np.inf)
    for n, i in enumerate(idx):
        loc, nrm, fi, d = bvh.find_nearest(verts[i], RAIO)
        if loc is not None: out[n] = d if (verts[i] - loc).dot(nrm) >= 0 else -d
    return out


IDX = {nome: np.nonzero(a)[0][::AMOSTRA] for nome, a, _ in PARES}
v0 = [Vector(v) for v in co0]; REF = {}; bv0 = {}
for nome, a, b in PARES:
    k = id(b)
    if k not in bv0: bv0[k] = BVHTree.FromPolygons(v0, FACES[k])
    REF[nome] = medir(v0, bv0[k], IDX[nome])
R.animation_data.action = act
pior = {nome: [-9.0, None, 9.0, None, -9.0, None] for nome, _, _ in PARES}   # nova penetração, menor distância fora, afundou na roupa   # [maior profundidade (m, + = dentro), quadro, menor distância fora, quadro]
falhas = {}
quadros = QS if QS else range(n0, n1 + 1, PASSO)
for q in quadros:
    sc.frame_set(q)
    co, no = malha_atual()
    verts = [Vector(v) for v in co]
    bvhs = {}
    for nome, a, b in PARES:
        k = id(b)
        if k not in bvhs: bvhs[k] = BVHTree.FromPolygons(verts, FACES[k])
        agora = np.abs(medir(verts, bvhs[k], IDX[nome])); ref = np.abs(REF[nome])
        longe = ref > 0.04                                             # longe da outra região no repouso (> 4 cm): só o que pode colidir
        d = agora[longe]; d = d[np.isfinite(d)]
        fora_min = d.min() if len(d) else 9.0
        if globals().get("DETALHE") and fora_min < 0.003:
            ii = IDX[nome][longe]; aa = agora[longe]; j = int(np.argmin(np.where(np.isfinite(aa), aa, 9)))
            vi = ii[j]; print(f"    q{q} {nome}: {fora_min*1000:.1f} mm  vértice {vi} ({dom[vi]}) em {tuple(round(x,3) for x in co[vi])}")
        dentro_max = 0.0; afund = 0.0
        if fora_min < 0.001: dentro_max = 0.001 - fora_min + 1e-6     # encostou a menos de 1 mm: marcado para olhar na foto
        P = pior[nome]
        if dentro_max > P[0]: P[0], P[1] = dentro_max, q
        if fora_min < P[2]: P[2], P[3] = fora_min, q
        if afund > P[4]: P[4], P[5] = afund, q
        if dentro_max > 0.001 or afund > 0.002: falhas.setdefault(nome, []).append((q, round(dentro_max * 1000, 1), round(afund * 1000, 1)))
print("MEMBROS × CORPO — vértices a mais de 4 cm da outra região no repouso: menor distância até a superfície dela (marca < 1 mm)")
for nome, (dm, qd, fm, qf, af, qa) in pior.items():
    print(f"  {nome}: entrou {max(0, dm) * 1000:.1f} mm (q{qd}) | pele sob a roupa afundou {max(0, af) * 1000:.1f} mm (q{qa}) | menor distância fora {fm * 1000:.1f} mm (q{qf})")
print("FALHAS (quadro, entrou mm, afundou mm):", {k: (len(v), v[:40]) for k, v in falhas.items()} if falhas else "nenhuma")
