# Planar com a pipa (05/10/2026), v3. Eduardo: "quando o jogador pular ou cair de um prédio alto ou de um pulo duplo ele
# pega a pipa e começa a planar com a pipa e ao chegar no chão a pipa é guardada". Esta é a pose do VOO; pegar e guardar
# vêm depois, uma de cada vez.
# Pedidos: "a pipa tá muito grande", "o corpo precisa ficar mais inclinado para trás", "quando fizer o movimento de
# direita ou de esquerda o corpo precisa ser jogado um pouco mais para um lado ou para o outro" e "é melhor ele segurar
# nas varetas da pipa em vez de segurar na corda" (v2 do cabresto descartada).
# - Pipa do jogo (Pipa.ConstruirMalha) em escala 1,3 (era 1,8): 1,09 m de largura. Bico 20° acima do horizonte.
# - Pegada de asa-delta na vareta atravessada, 28 cm para cada lado do centro, palmas para a frente. A vareta fica colada
#   na seda; onde a mão fecha, a seda sobe por cima dos dedos (Eduardo: "precisa parecer que a mão eleva a seda"): a
#   seda é subdividida e cada ponto sobe até 5 mm acima da pele, caindo com inclinação de papel esticado (SEDA_K).
# - Corpo pendurado na vareta, 18° para trás (pés à frente), joelhos um pouco dobrados, pés soltos.
# - Curva (como o empinar_lados): laço de 2 s, quadro 0 = curva para a direita, 15 = reto, 30 = curva para a esquerda; o
#   corpo é jogado para o lado da curva em volta da vareta, a pipa inclina para o mesmo lado e a cabeça olha para lá.
#   No jogo o mouse escolhe o quadro.
# Grava SÓ a ação "planar" (nova) e a do objeto "pipa_planar".
import bpy, math, bmesh
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]; folga_dedos = g["folga_dedos"]
ANG0 = g["ANG0"]
sc = bpy.context.scene
NOME = "planar"; CICLO = 60; N = CICLO + 1

ESC = 1.3; R_VAR = 0.016 * ESC / 2; Y_CRUZ = 0.08 * ESC
GAP = R_VAR                                    # vareta colada embaixo da seda
SEDA_K = 0.45                                  # queda da seda levantada pela mão (m por m)
PEGA = 0.28
BICO = math.radians(globals().get("BICO_G", 15))   # 20° baixava a traseira da pipa na cabeça
INCLINA = 18.0                                 # corpo para trás (pés à frente)
ROL_CORPO, ROL_PIPA, OLHA = 12.0, 6.0, 15.0    # na curva
FRENTE = globals().get("FRENTE_G", 0.0)    # vareta em relação aos ombros (atrás: a cabeça fica à frente dela, como pendurado numa barra)
ALCANCE = globals().get("ALCANCE_G", 0.85)    # mão em % do braço esticado (folga para a curva)
g["RAIO"] = R_VAR

# ---- pipa (recria com o tamanho novo)
old = bpy.data.objects.get("pipa_planar")
if old:
    me_old = old.data; bpy.data.objects.remove(old)
    if me_old.users == 0: bpy.data.meshes.remove(me_old)
for n in ("cabresto_planar",):                 # sobra da v2
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
for n in ("cabresto_planar",):
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
me = bpy.data.meshes.new("pipa_planar"); bm = bmesh.new()
top, right, bottom, left, cen = [Vector(v) * ESC for v in ((0, 0.55, 0), (0.42, 0.08, 0), (0, -0.45, 0), (-0.42, 0.08, 0), (0, 0.08, 0.02))]
vs = [bm.verts.new(v) for v in (top, right, bottom, left, cen)]
for a, b in ((0, 3), (3, 2), (2, 1), (1, 0)): bm.faces.new((vs[a], vs[b], vs[4]))
bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=64, use_grid_fill=True)    # seda fina para subir sobre a mão
SEDA = set(bm.faces)
for comp, rot, cy, cz in ((1.0 * ESC, None, 0.05 * ESC, -R_VAR), (0.84 * ESC, 'Z', Y_CRUZ, -GAP)):
    r = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=R_VAR, radius2=R_VAR, depth=comp)
    M = Matrix.Rotation(math.radians(90), 4, 'X')
    if rot: M = Matrix.Rotation(math.radians(90), 4, 'Z') @ M
    bmesh.ops.transform(bm, matrix=Matrix.Translation((0, cy, cz)) @ M, verts=r["verts"])
for f in bm.faces: f.material_index = 0 if f in SEDA else 1
bm.to_mesh(me); bm.free()
pipa = bpy.data.objects.new("pipa_planar", me); sc.collection.objects.link(pipa); pipa.rotation_mode = 'QUATERNION'
for nome_m, cor in (("pipa_planar_vela", (0.95, 0.35, 0.12, 1)), ("pipa_planar_vareta", (0.54, 0.42, 0.27, 1))):
    m = bpy.data.materials.get(nome_m) or bpy.data.materials.new(nome_m); m.diffuse_color = cor; me.materials.append(m)

def lado(t): return math.cos(2 * math.pi * t)          # +1 curva para a direita (quadro 0), -1 para a esquerda (30)

DEDOS = None; BARRA = None; LOG = []
def pose(fr):
    global DEDOS, BARRA
    t = fr / CICLO; s = lado(t)
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    for l, sg in (("Left", 1), ("Right", -1)):
        rotW(l + "Shoulder", Quaternion(F, math.radians(sg * 14)))     # clavículas sobem com os braços para cima
    if BARRA is None:
        meio = (P("LeftArm") + P("RightArm")) * 0.5
        braco = (P("LeftForeArm") - P("LeftArm")).length + (P("LeftHand") - P("LeftForeArm")).length
        Rm = quadro_mao("Left", (U + L * 0.12).normalized(), F)
        h = 0.3
        for _ in range(80):
            barra = meio + F * FRENTE + U * h
            no = barra + L * PEGA - F * (R_VAR + 0.021) + U * 0.016
            d = (no - Rm @ OFF["Left"] - P("LeftArm")).length
            h += (ALCANCE * braco - d) * 0.8
        BARRA = barra; LOG.append(f"vareta {h:.3f} m acima dos ombros, braço {braco:.3f}")
    # corpo pendurado na vareta: para trás e jogado para o lado da curva
    qi = Quaternion(EIXO, math.radians(INCLINA))                    # + = pés à frente (conferido na foto de lado)
    Mh = Wm("Hips")
    setW("Hips", Matrix.Translation(BARRA) @ qi.to_matrix().to_4x4() @ Matrix.Translation(-BARRA) @ Mh)
    # curva: o corpo é jogado para o lado em volta dos ombros e o peito volta 60% (ombros quase nivelados: os braços,
    # quase esticados, continuam alcançando a vareta); quem vai para o lado é o quadril e as pernas
    qr = Quaternion(qi @ F, math.radians(-ROL_CORPO * s))
    ombros = (P("LeftArm") + P("RightArm")) * 0.5
    Mh = Wm("Hips")
    setW("Hips", Matrix.Translation(ombros) @ qr.to_matrix().to_4x4() @ Matrix.Translation(-ombros) @ Mh)
    rotW("Spine2", Quaternion(qi @ F, math.radians(0.6 * ROL_CORPO * s)))
    q = qr @ qi
    rotW("Neck", Quaternion(q @ EIXO, math.radians(-7)))               # cabeça olha adiante (compensa a inclinação)
    rotW("Head", Quaternion(q @ EIXO, math.radians(-6)))
    rotW("Neck", Quaternion(q @ EIXO, math.radians(-6 * abs(s))))     # na curva abaixa um pouco a cabeça (folga da pipa)
    rotW("Head", Quaternion(q @ EIXO, math.radians(-5 * abs(s))))
    rotW("Neck", Quaternion(q @ U, math.radians(-OLHA * s * 0.5)))    # e para o lado da curva
    rotW("Head", Quaternion(q @ U, math.radians(-OLHA * s * 0.5)))
    Fc, Uc, Lc = q @ F, q @ U, q @ L
    # pernas: joelhos um pouco dobrados para a frente, pés soltos; na curva as pernas ficam um pouco para fora
    pes = {}
    for l in ("Left", "Right"):
        fora = Lc if l == "Left" else -Lc
        A = P(l + "UpLeg"); la = (P(l + "Leg") - A).length; lb = (P(l + "Foot") - P(l + "Leg")).length
        k = math.radians(24.0)
        dist = math.sqrt(la * la + lb * lb + 2 * la * lb * math.cos(k))
        alvo = A + (-Uc + Fc * 0.10 - fora * 0.02 + Lc * (0.05 * s)).normalized() * dist
        ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, A + Fc * 0.6 - Uc * 0.3)
        p = 0.0; Rq = q.to_matrix()
        for _ in range(120):
            canela = (P(l + "Foot") - P(l + "Leg")).normalized()
            tz = math.degrees(canela.angle(Rq @ (Quaternion(EIXO, math.radians(-p)) @ F))) - ANG0
            if tz > -22: p += 1.0
            else: break
        Rf = Rq @ Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        pes[l] = round(tz)
    # pipa inclinada para o lado da curva, em volta do centro da vareta
    qp = Quaternion(F, math.radians(ROL_PIPA * s))
    y = qp @ (F * math.cos(BICO) + U * math.sin(BICO)); x = qp @ (-L); z = x.cross(y).normalized()
    Mp = Matrix((x, y, z)).transposed().to_4x4(); Mp.translation = BARRA - y * Y_CRUZ + z * GAP
    pipa.matrix_world = Mp
    # mãos fechadas na vareta (pegada por cima, palma para a frente)
    erros = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        c = BARRA + qp @ (fora * PEGA)
        Rm = quadro_mao(l, qp @ (U + fora * 0.12).normalized(), qp @ F)
        alvo = c + qp @ (-F * (R_VAR + 0.021) + U * 0.016) - Rm @ OFF[l]
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") + (q @ fora) * 0.40 - Fc * 0.12 - Uc * 0.05)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    # dedos: pegada calculada uma vez (a mão não se mexe em relação à vareta) e repetida — sem tremor
    if DEDOS is None:
        g["L"] = qp @ L
        for l in ("Left", "Right"):
            fora = L if l == "Left" else -L
            envolver(l, BARRA + qp @ (fora * PEGA), 1.0)
        LOG.append("folga dedos E %.4f D %.4f" % (folga_dedos("Left", BARRA + qp @ (L * PEGA)), folga_dedos("Right", BARRA - qp @ (L * PEGA))))
        g["L"] = L
        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:
        for n, e in DEDOS.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
        upd()
    return erros, pes

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for i in range(N):
    erros, pes = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    pipa.keyframe_insert("location", frame=i); pipa.keyframe_insert("rotation_quaternion", frame=i)
    if i % 5 == 0: LOG.append(f"{i:2d} erroIK E {erros['Left']} D {erros['Right']} tornozelo E {pes['Left']} D {pes['Right']}")
if pipa.animation_data and pipa.animation_data.action:
    pipa.animation_data.action.name = "pipa_planar"; pipa.animation_data.action.use_fake_user = True
for n in ("carretel_manivela", "linha_empinar"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
sc.frame_start = 0; sc.frame_end = CICLO - 1; sc.frame_set(0); sc.render.fps = 30
# ---- seda levantada pela mão: a mão fica parada em relação à pipa, então basta um quadro
import numpy as np
sc.frame_set(15); dg = bpy.context.evaluated_depsgraph_get()
C = bpy.data.objects["Default"]; ev = C.evaluated_get(dg); mc = ev.to_mesh()
inv = pipa.matrix_world.inverted() @ C.matrix_world
nomes = {gr.index: gr.name for gr in C.vertex_groups}
mao = np.array([tuple(inv @ v.co) for v in mc.vertices if v.groups and "Hand" in nomes[max(v.groups, key=lambda x: x.weight).group]])
ev.to_mesh_clear()
mao = mao[mao[:, 2] > -0.05]
idx = sorted({i for pl in me.polygons if pl.material_index == 0 for i in pl.vertices})
co = np.array([tuple(me.vertices[i].co) for i in idx])
d = np.sqrt((co[:, None, 0] - mao[None, :, 0]) ** 2 + (co[:, None, 1] - mao[None, :, 1]) ** 2)
req = np.maximum(co[:, 2], np.max(mao[None, :, 2] + 0.008 - 1.5 * d, axis=1))   # nunca abaixo disto (pele + 8 mm)
# seda esticada: membrana apoiada nos dedos (cada ponto = média dos vizinhos, sem descer do mínimo), presa na base longe da mão
pos = {i: k for k, i in enumerate(idx)}
viz = [[] for _ in idx]
for e in me.edges:
    a_, b_ = e.vertices
    if a_ in pos and b_ in pos: viz[pos[a_]].append(pos[b_]); viz[pos[b_]].append(pos[a_])
perto = np.min(d, axis=1) < 0.12
z = req.copy()
for _ in range(400):
    media = np.array([z[v].mean() if v else z[k] for k, v in enumerate(viz)])
    z = np.where(perto, np.maximum(req, media), co[:, 2])
novo = np.maximum(co[:, 2], z)
for i, zz in zip(idx, novo): me.vertices[i].co.z = float(zz)
me.update()
LOG.append(f"seda: {int((novo > co[:, 2] + 1e-4).sum())} pontos levantados, até {1000 * float((novo - co[:, 2]).max()):.1f} mm")
sc.frame_set(0)
print("\n".join(LOG))
