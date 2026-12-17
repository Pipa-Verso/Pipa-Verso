# Conferência da ação digo_tropecar (17/10/2026) em TODOS os quadros: tornozelo (lei), biomecânica (tools/animacao/biomecanica.py),
# torção do braço (Twist ≤ 36°), chão medido na MALHA (nada abaixo de z = 0; contato das mãos/joelho/pés ≤ 8 mm) e antebraço/mão
# dentro do corpo. Imprime o pior de cada lei e os quadros fora.
import bpy, sys, importlib, math
import numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils.kdtree import KDTree
ACAO = globals().get("ACAO", "digo_tropecar")
SO = globals().get("SO", ("pe", "punho", "chao", "corpo"))
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read())
act = bpy.data.actions[ACAO]; n0, n1 = int(act.frame_range[0]), int(act.frame_range[1])

R.animation_data.action = None; zera(); bpy.context.view_layer.update()
bio = Biomecanica(R)
R.animation_data.action = act

if "pe" in SO:
    fora = []
    for q in range(n0, n1 + 1):
        sc.frame_set(q)
        for L, _ in LADOS:
            d = tornozelo_graus(L)
            if d < -20.5 or d > 35.5: fora.append((q, L[0], round(d, 1)))
    print("TORNOZELO fora da lei:", fora if fora else "nenhum")

if "bio" in SO:
    pior, fora = bio.conferir_acao(ACAO)
    print(Biomecanica.resumo(pior, fora))
    chaves = sorted(pior, key=lambda k: -abs(pior[k][0]))
    print("piores:", {k: pior[k] for k in chaves[:14]})
    if fora: print("quadros fora (até 40):", fora[:40])
    R.animation_data.action = act

def punho(L):
    """extensão(−)/flexão(+) e desvio lateral do punho, medidos na geometria: antebraço (ForeArm→Hand), mão (Hand→meio dos dedos)
    e a normal da palma girada com a mão; desconta o repouso"""
    fa = (cab(f"{L}Hand") - cab(f"{L}ForeArm")).normalized(); hd = (cab(f"{L}HandMiddle1") - cab(f"{L}Hand")).normalized()
    Rf = (mw @ PB[f"{L}ForeArm"].matrix).to_3x3().normalized() @ rest_w(f"{L}ForeArm").to_3x3().normalized().inverted()
    n = (Rf @ Vector((0, 0, -1))); n = (n - fa * n.dot(fa)).normalized()   # lado da palma do ANTEBRAÇO (gira com a pronação)
    lat = fa.cross(n).normalized()
    def ang(v, eixo_plano):
        x = v.dot(fa); y = v.dot(eixo_plano); return math.degrees(math.atan2(y, x))
    return ang(hd, n), ang(hd, lat)
from mathutils import Vector
R.animation_data.action = None; zera(); bpy.context.view_layer.update()
PR = {L: punho(L) for L, _ in LADOS}
R.animation_data.action = act
if "punho" in SO:
    pf = {}; fora = []
    for q in range(n0, n1 + 1):
        sc.frame_set(q); bpy.context.view_layer.update()
        for L, _ in LADOS:
            f, l = punho(L); f -= PR[L][0]; l -= PR[L][1]
            for k, v in (("flex", f), ("lat", l)):
                if abs(v) > abs(pf.get((L, k), (0, 0))[0]): pf[(L, k)] = (round(v, 1), q)
            if abs(f) > 80.5 or abs(l) > 30.5: fora.append((q, L[0], round(f), round(l)))
    print("PUNHO (geometria) pior:", pf, "fora:", fora[:30] if fora else "nenhum")

if "torcao" in SO:
    pt = (0, 0)
    for q in range(n0, n1 + 1):
        sc.frame_set(q); bpy.context.view_layer.update()
        for L, _ in LADOS:
            g = giro_entre(f"{L}Arm", f"{L}ArmTwist")
            if g > pt[0]: pt = (g, q)
    print(f"TORÇÃO braço (Arm→ArmTwist): pior {pt[0]:.1f}° no quadro {pt[1]} [lei ≤ 36]")

if "chao" in SO or "corpo" in SO:
    g = L_._grupos(); dom = g["dom"]
    maos = np.nonzero(np.char.startswith(dom.astype(str), "LeftHand") | np.char.startswith(dom.astype(str), "RightHand"))[0]
    joelho = np.nonzero(np.isin(dom, ["LeftLeg"]))[0]
    joelho_d = np.nonzero(np.isin(dom, ["RightLeg"]))[0]
    pes = {L: np.nonzero(np.isin(dom, [f"{L}Foot", f"{L}ToeBase"]))[0] for L, _ in LADOS}
    braco = g["amostra"]; tronco = g["tronco"]
    abaixo = (0.0, None); linhas = []; inv = []
    for q in range(n0, n1 + 1):
        sc.frame_set(q)
        co, no = malha_atual()
        zmin = co[:, 2].min()
        if zmin < abaixo[0]: abaixo = (zmin, q)
        if "chao" in SO and q % 1 == 0:
            linhas.append((q, round(1000 * co[maos, 2].min(), 1), round(1000 * co[joelho, 2].min(), 1), round(1000 * co[joelho_d, 2].min(), 1),
                           round(1000 * co[pes["Left"], 2].min(), 1), round(1000 * co[pes["Right"], 2].min(), 1)))
        if "corpo" in SO:
            kd = KDTree(len(tronco))
            for i, t in enumerate(tronco): kd.insert(co[t], i)
            kd.balance()
            pior = -1.0
            for i in braco:
                _, j, d = kd.find(co[i]); t = tronco[j]
                if d > 0.06: continue
                prof = -float(np.dot(co[i] - co[t], no[t]))
                pior = max(pior, prof)
            if pior > 0.0: inv.append((q, round(1000 * pior, 1)))
    print(f"CHÃO: ponto mais baixo da malha {1000 * abaixo[0]:.1f} mm no quadro {abaixo[1]} [lei: nada abaixo de 0, folga 1 mm]")
    if "chao" in SO:
        print("quadro | mãos | joelho esq | joelho dir | pé esq | pé dir  (mm do chão, menor ponto de cada parte)")
        for l in linhas:
            if l[0] in (1, 10, 20, 27, 28, 30, 33, 38, 42, 46, 50, 53, 55, 56, 58, 62, 66, 70, 76, 80, 84, 86, 88, 92, 96, 100, 104, 110, 120, 128, 135):
                print(l)
    if "corpo" in SO: print("ANTEBRAÇO/MÃO dentro do corpo (quadro, mm):", inv if inv else "nenhum")
