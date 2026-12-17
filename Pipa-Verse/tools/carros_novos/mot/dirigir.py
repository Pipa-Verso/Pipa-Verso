# Motorista dirigindo (06/10/2026, Eduardo: "todo carro que estiver andando precisa ter um npc dentro do carro").
# Sentado no banco do motorista, costas no encosto; mãos no aro do volante às 9 h e 3 h, pegada de verdade (palma atrás
# do aro, dedos passam por fora e fecham pela frente até encostar no aro, polegar por dentro); pé direito com a bola no
# acelerador e o calcanhar no assoalho; pé esquerdo descansando no assoalho ao lado da embreagem. Laço de 2 s: respiração
# leve e uma olhada rápida para o retrovisor. Tudo medido pela malha de cada carro (CARROS: medidas no referencial do
# carro, centro no chão, frente = -Y como o avatar). Grava SÓ a ação "dirigir_<carro>".
import bpy, math, json
import numpy as np
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; ss = g["ss"]; DEDOS = g["DEDOS"]
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca")
CARROS = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\carros_medidas.json", encoding="utf-8"))   # 16/10: carros sem marca
C = CARROS[CARRO]; NOME = "dirigir_" + CARRO.lower(); CICLO = 60; N = CICLO + 1
def W(p): return O + Vector(p)

# ---- aro do volante pela malha: a ilha (parte solta) em forma de anel com o maior diâmetro; a peça do volante pode vir
#      junto com a coluna de direção e o cubo (no Chevette o centro de tudo junto caía fora do aro)
import bmesh
ov = bpy.data.objects[C["volante"]]; Mv = ov.matrix_world
bm = bmesh.new(); bm.from_mesh(ov.data); bm.verts.ensure_lookup_table(); vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    pilha = [v]; vis.add(v.index); ps = []
    while pilha:
        a = pilha.pop(); ps.append(tuple(Mv @ a.co))
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vis: vis.add(b.index); pilha.append(b)
    if len(ps) >= 30: ilhas.append(np.array(ps))
bm.free()
melhor = None
for Pi in ilhas:
    ci = Pi.mean(axis=0); _, S, Vt = np.linalg.svd(Pi - ci); n = Vt[2]
    rp = np.linalg.norm((Pi - ci) - np.outer((Pi - ci) @ n, n), axis=1)
    anel = S[2] / max(S[0], 1e-6) < 0.25 and np.percentile(rp, 5) > 0.6 * rp.max()      # plano e oco no meio
    if anel and 0.25 < 2 * rp.max() < 0.6 and (melhor is None or rp.max() > melhor[0]): melhor = (rp.max(), Pi)
if melhor: Pa = melhor[1]
else:                                                # aro ligado aos raios numa peça só (Fusca): a borda do volante
    Pt = max(ilhas, key=len); ct = Pt.mean(axis=0); _, _, Vt0 = np.linalg.svd(Pt - ct)
    rpt = np.linalg.norm((Pt - ct) - np.outer((Pt - ct) @ Vt0[2], Vt0[2]), axis=1); Pa = Pt[rpt > 0.7 * rpt.max()]
ca = Pa.mean(axis=0)
_, _, Vt = np.linalg.svd(Pa - ca); NV = Vector(Vt[2]).normalized()
if NV.dot(-F) < 0: NV = -NV                          # normal apontando para o motorista
CV = Vector(ca); rpa = np.linalg.norm((Pa - ca) - np.outer((Pa - ca) @ np.array(NV), np.array(NV)), axis=1)
RC = float((rpa.min() + rpa.max()) / 2); TUBO = float(max((rpa.max() - rpa.min()) / 2, 0.009))
if C.get("aro"): RC, TUBO = C["aro"]["raio"], C["aro"]["tubo"]      # aro medido à mão (ônibus: volante Mercedes, seção achatada)
print("aro achado:", "anel" if melhor else "SEM anel (todas as ilhas)", "centro", tuple(round(x, 3) for x in CV - O), "raio %.3f tubo %.4f" % (RC, TUBO))
UPV = (U - NV * U.dot(NV)).normalized(); LADO = UPV.cross(NV).normalized()
if LADO.dot(L) < 0: LADO = -LADO                     # LADO = esquerda do motorista no plano do volante
ANG_MAO = math.radians(C.get("mao_graus", 15))       # acima da horizontal: 9 h e 3 h "subidos"
def radial(l):
    s = 1 if l == "Left" else -1
    return (LADO * s * math.cos(ANG_MAO) + UPV * math.sin(ANG_MAO)).normalized()
def aro(l): return CV + radial(l) * RC
def dist_aro(p):                                     # distância do ponto ao círculo central do aro
    v = p - CV; h = v.dot(NV); pl = v - NV * h
    return math.sqrt(max(0.0, (pl.length - RC) ** 2 + h * h))

def fechar_dedos(l):
    """cada falange dobra só até encostar no aro (pele 1,7 cm), polegar por dentro do aro sem atravessar"""
    if C.get("dedos_como"): _dedos_fixos(l); return                     # ônibus: pegada fixa (sem busca: rápido)
    t1, t2, t3 = (G.pose.bones[f"{l}HandThumb{k}"] for k in (1, 2, 3))
    pts = lambda: [G.matrix_world @ G.pose.bones[f"{l}HandThumb2"].head, G.matrix_world @ G.pose.bones[f"{l}HandThumb3"].head,
                   G.matrix_world @ G.pose.bones[f"{l}HandThumb3"].tail]
    for pb in (t1, t2, t3): pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
    melhor = None
    for a1 in range(-50, 61, 5):
        for a2 in range(0, 61, 10):
            t1.rotation_euler = (math.radians(a1), 0, 0); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
            ds = [dist_aro(p) for p in pts()]
            if min(ds) < TUBO + 0.013: continue
            nota = sum(ds)
            if melhor is None or nota < melhor[0]: melhor = (nota, a1, a2)
    a1, a2 = (melhor[1], melhor[2]) if melhor else (0, 0)
    t1.rotation_euler = (math.radians(a1), 0, 0); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
    for d in DEDOS:
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
        upd()
        for k, lim in ((1, 95), (2, 100), (3, 80)):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]
            prox = (lambda: G.matrix_world @ G.pose.bones[f"{l}Hand{d}{k + 1}"].head) if k < 3 else (lambda: G.matrix_world @ G.pose.bones[f"{l}Hand{d}3"].tail)
            ang = 0.0
            while ang < lim:
                if dist_aro(prox()) <= TUBO + 0.017: break
                ang += 3.0; pb.rotation_euler = (math.radians(ang), 0, 0); upd()
    # ônibus (06/10, Eduardo: "a mão no volante tem que ficar fechada... igual a do chevete"): dedos e polegar com as
    # rotações da pegada aprovada do Chevette (dirigir_chevette, quadro 1), em vez da busca por contato
    if C.get("dedos_como"): _dedos_fixos(l)
_DEDOS_CACHE = {}
PEGADA = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\pegada_chevette.json")) if C.get("pegada") == "chevette" else {}
def _dedos_fixos(l):
    if True:
        ac = bpy.data.actions[C["dedos_como"]]
        for d in list(DEDOS) + ["Thumb"]:
            for k in (1, 2, 3):
                nb = f"{l}Hand{d}{k}"; pb = G.pose.bones[nb]
                e = [0.0, 0.0, 0.0]; q = [1.0, 0.0, 0.0, 0.0]; te = tq = False
                for fc in _fcurves(ac):
                    if fc.data_path == f'pose.bones["{nb}"].rotation_euler': e[fc.array_index] = fc.evaluate(1); te = True
                    if fc.data_path == f'pose.bones["{nb}"].rotation_quaternion': q[fc.array_index] = fc.evaluate(1); tq = True
                if te: pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
                elif tq: pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q
        upd()
def _fcurves(ac):
    if hasattr(ac, "fcurves") and len(ac.fcurves): return ac.fcurves
    return [fc for ly in ac.layers for st in ly.strips for cb in st.channelbags for fc in cb.fcurves]
def folga_dedos(l):
    m = 9.0
    for d in DEDOS:
        for k in (2, 3): m = min(m, dist_aro(G.matrix_world @ G.pose.bones[f"{l}Hand{d}{k}"].head) - TUBO)
        m = min(m, dist_aro(G.matrix_world @ G.pose.bones[f"{l}Hand{d}3"].tail) - TUBO)
    return m

for pb in G.pose.bones: pb.matrix_basis.identity()
# NLA da sequência "mostrar" desligada: senão ela devolve a pose sentada e o repouso medido abaixo sai errado
# (06/10: H_TORN saiu 0,344 m em vez de ~0,08 e o pé do ônibus mirava 26 cm acima do acelerador)
for _t in G.animation_data.nla_tracks: _t.mute = True
G.animation_data.action = None; upd()
def flexao(l):                                       # + = ponta do pé para cima (dorsiflexão) em relação ao neutro
    c = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized()
    return N0[l] - math.degrees(c.angle(f))
N0 = {}
for l in ("Left", "Right"):
    c = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized(); N0[l] = math.degrees(c.angle(f))
# sola: tornozelo acima do calcanhar e da bola, medidos no repouso (pé plano no chão)
H_TORN = P("LeftFoot").z - O.z; ANK_BOLA = (P("LeftToeBase") - P("LeftFoot")).dot(F)

EXTRA_TRONCO = {}
def pose(t):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    resp = math.sin(2 * math.pi * t)
    Mh = Wm("Hips"); Mh.translation = W(C["quadril"]) + U * 0.003 * resp; setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(C["encosto_graus"] + 8)))
    rotW("Spine1", Quaternion(EIXO, math.radians(-4 + 0.8 * resp)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-4)))
    # alcance do câmbio (dirigir_clipes): tronco gira para a direita e inclina para a frente; ombro direito avança
    giro, incl, ombro = EXTRA_TRONCO.get("w", 0.0) * 12.0, EXTRA_TRONCO.get("w", 0.0) * 6.0, EXTRA_TRONCO.get("w", 0.0) * 14.0
    if giro:
        rotW("Spine1", Quaternion(U, math.radians(giro * 0.5))); rotW("Spine2", Quaternion(U, math.radians(giro * 0.5)))
        rotW("Spine1", Quaternion(EIXO, math.radians(-incl)))
        rotW("RightShoulder", Quaternion(U, math.radians(ombro)))
    olhar = 18 * ss(max(0.0, 1 - abs(t - 0.55) / 0.12))
    rotW("Neck", Quaternion(EIXO, math.radians(-(C["encosto_graus"] + 2))))
    rotW("Head", Quaternion(EIXO, math.radians(-4)))
    rotW("Head", Quaternion(U, math.radians(olhar)))
    info = {}
    # ---- pés: calcanhar e bola nos pontos medidos; tornozelo por cima do calcanhar, pé alinhado calcanhar->bola
    for l, pe in (("Right", C["pe_dir"]), ("Left", C["pe_esq"])):
        cal, bola = W(pe["calcanhar"]), W(pe["bola"])
        d = (bola - cal).normalized(); ang = math.atan2(d.dot(U), d.dot(F))           # + = ponta para cima
        Rq = Quaternion(EIXO, ang)
        tornozelo = bola + Rq @ (-F * ANK_BOLA + U * (H_TORN - 0.012))
        polo = P(l + "UpLeg") + F * 0.6 + U * 0.35 + L * (C.get("joelho_esq_fora", 0.12) if l == "Left" else -C.get("joelho_dir_fora", 0.12))
        e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
        Mf = Wm(l + "Foot"); Rn = (Rq.to_matrix() @ RF[l]).to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        info[l] = (round(e, 3), round(flexao(l), 1))
    # ---- mãos: palma atrás do aro, dedos para fora passando por cima do aro e fechando pela frente
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        # pegada de verdade às 9 h / 3 h: palma abraça o aro por FORA (virada para o centro do volante), punho->dedos
        # para a frente (painel), dedos passam pela frente do aro e fecham por trás; polegar por dentro
        s_ = 1 if l == "Left" else -1
        tang = (-LADO * s_ * math.sin(ANG_MAO) + UPV * math.cos(ANG_MAO)).normalized()
        y_t = (-NV * 0.9 + tang * 0.25).normalized(); p_t = -radial(l)
        junta = aro(l) + radial(l) * (TUBO + 0.021) - NV * 0.016
        if C.get("pegada") == "cima":
            # volante quase deitado (ônibus): mão por CIMA do aro, palma para baixo, dedos para a frente-fora fechando
            # por fora e por baixo do aro (como o motorista de ônibus segura)
            y_t = (radial(l) * 0.55 + UPV * 0.85).normalized(); p_t = -NV       # palma para baixo (conferido na gravação, não na prévia)
            junta = aro(l) + NV * (TUBO + 0.022) - radial(l) * 0.012
        Rm = quadro_mao(l, y_t, p_t)
        alvo = junta - Rm @ OFF[l]
        if C.get("pegada") == "chevette":
            # ônibus (06/10): MESMA pegada do Chevette aprovado — mão no referencial do aro (radial, tangente, normal)
            # medida no Chevette (pegada_chevette.py) e posta no ponto do aro do ônibus
            rr = radial(l); Fa = Matrix((rr, NV.cross(rr).normalized(), NV)).transposed().to_4x4(); Fa.translation = aro(l)
            Mh = Fa @ Matrix(PEGADA[l]); alvo = Mh.translation.copy(); Rm = Mh.to_3x3().normalized()
        polo = P(l + "Arm") - U * 0.5 + fora * 0.45 - F * 0.25            # mesmo polo da troca de marcha (sem virada do cotovelo)
        e = ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        Mh2 = Wm(l + "Hand"); sc3 = Mh2.to_scale(); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(sc3.to_4d()))
        fechar_dedos(l)
        info[l + "M"] = (round(e, 3), round(folga_dedos(l), 3))
    upd()
    return info

acao = bpy.data.actions.get(NOME)
if acao: bpy.data.actions.remove(acao)
acao = bpy.data.actions.new(NOME); G.animation_data_create(); G.animation_data.action = acao
for pb in G.pose.bones: pb.rotation_mode = 'QUATERNION'
LOG = []
for f in range(N):
    inf = pose(f / CICLO)
    for pb in G.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.keyframe_insert("rotation_quaternion", frame=f)
        if pb.name == "Hips": pb.keyframe_insert("location", frame=f)
    if f % 15 == 0: LOG.append((f, inf))
acao.use_fake_user = True
bpy.context.scene.frame_start = 0; bpy.context.scene.frame_end = CICLO; bpy.context.scene.frame_set(0)
print(NOME, "pronto; aro raio %.3f tubo %.4f" % (RC, TUBO))
for f, inf in LOG: print(" q", f, inf)
