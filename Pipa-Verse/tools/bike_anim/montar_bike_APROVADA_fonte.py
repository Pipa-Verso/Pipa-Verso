# Montar na bike (06/10/2026). Eduardo: "Pode fazer" (montar e descer animados; subir/descer só no E).
# - Começa em pé ao lado esquerdo da bike (quadril 26 cm à esquerda do meio dela; mão direita um pouco à frente), braços soltos, olhando para a frente.
# - Já começa segurando as duas manoplas, tronco virado 30° para a bike (no jogo a entrada mistura 0,25 s).
# - 0–14: o quadril vai para cima do pé esquerdo (apoio).
# - 14–26: a perna direita passa pela frente da esquerda e por cima do quadro baixo (vão à frente do selim, tubo a
#   ~0,32–0,41 m): o pé sobe até 0,50 m, acompanhando a canela, e pousa plano do outro lado; o quadril centraliza.
# - 26–34: o pé esquerdo dá um passinho para dentro (lugar do parado) e o corpo assenta na pose parada.
# - 34–36: igual ao quadro 0 do parado_bike_APROVADA (emenda com o parado).
# Bike inclinada 4° (como no parado; no jogo a bike estacionada também fica a 4°), pedivela a 90°.
# Grava SÓ a ação "montar_bike" (nova). Lê (sem mudar) parado_bike_APROVADA.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; ss = g["ss"]; curva = g["curva"]
sc = bpy.context.scene
NOME = "montar_bike"; N = 37
INCLINA = math.radians(4.0); QL = Quaternion((0, 1, 0), INCLINA)
MANOPLA = {"Left": Vector((0.186, -0.201, 0.956)), "Right": Vector((-0.186, -0.201, 0.956))}
R_MANOPLA = 0.016
def B(p): return O + QL @ p
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
def eh_braco(n): return any(n.startswith(l + p) for l in ("Left", "Right") for p in ("Arm", "ForeArm", "Hand"))
def eh_perna(n): return any(n.startswith(l + p) for l in ("Left", "Right") for p in ("UpLeg", "Leg", "Foot", "ToeBase"))

for n in ("pipa_planar", "pipa_pegar", "pipa_guardar", "carretel_manivela", "linha_empinar"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
# ---- fim: quadro 0 do parado aprovado (só leitura)
G.animation_data.action = bpy.data.actions["parado_bike_APROVADA"]; sc.frame_set(0); upd()
FIM = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
QUAD_FIM = P("Hips") - O
PE_FIM = {l: Wm(l + "Foot") for l in ("Left", "Right")}
MAO_FIM = {l: Wm(l + "Hand") for l in ("Left", "Right")}
# ---- começo: em pé ao lado esquerdo, braços soltos
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
LADO = Vector((0.26, 0.04, 0.0))                # em pé ao lado esquerdo da bike, um pouco atrás das manoplas
QUAD0 = P("Hips") - O + LADO
PE0 = {l: Wm(l + "Foot").translation - O + LADO for l in ("Left", "Right")}
rotW("LeftArm", Quaternion(F, math.radians(-48))); rotW("RightArm", Quaternion(F, math.radians(52)))   # braço direito junto ao corpo (o selim está ao lado)
rotW("LeftArm", Quaternion(EIXO, math.radians(-15))); rotW("RightArm", Quaternion(EIXO, math.radians(-42)))   # mão direita à frente da coxa, longe do bico do selim
INI_MAO = {l: Wm(l + "Hand").translation - O + LADO for l in ("Left", "Right")}
INI_MAO_R = {l: Wm(l + "Hand").to_quaternion() for l in ("Left", "Right")}
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
H_TORN = P("LeftFoot").z - O.z
PE0V = {l: RF[l].inverted() @ (P(l + "ToeBase") - P(l + "Foot")) for l in ("Left", "Right")}   # pé no espaço do próprio pé
def _neutro(l):
    c = (P(l + "Foot") - P(l + "Leg")).normalized(); f_ = (P(l + "ToeBase") - P(l + "Foot")).normalized()
    return math.degrees(c.angle(f_))
N0 = {l: _neutro(l) for l in ("Left", "Right")}

def quadril(f):
    """Quadril: vai para cima do pé esquerdo enquanto a perna direita passa; centraliza e desce entre os pés no pouso
    (pés abertos ~0,5 m); sobe para o parado quando o pé esquerdo dá o passinho para dentro."""
    A = Vector((0.27, 0.02, QUAD0.z - 0.01)); Bq = Vector((0.07, 0.0, 0.71))
    if f <= 14: return O + QUAD0.lerp(A, ss(f / 14))
    if f <= 20: return O + A
    if f <= 26: return O + A.lerp(Bq, ss((f - 20) / 6))
    return O + Bq.lerp(QUAD_FIM, ss(min(1.0, (f - 26) / 7)))

def pe(l, f):
    """Alvo do tornozelo (mundo) e se o pé está no ar."""
    if l == "Left":                                                       # fica; depois do pouso, passinho para dentro (27–33)
        a = PE0["Left"]; b = PE_FIM["Left"].translation - O
        if f <= 27: return O + a, False
        if f >= 33: return O + b, False
        u = ss((f - 27) / 6); return O + a.lerp(b, u) + U * (0.05 * math.sin(math.pi * u)), True
    a = PE0["Right"]; b = PE_FIM["Right"].translation - O
    if f <= 14: return O + a, False
    if f >= 26: return O + b, False
    # sobe à frente, passa por cima do vão do quadro (tubo a ~0,32–0,41 m) e desce por FORA do pedal direito
    pts = [a, a + Vector((-0.02, -0.10, 0.26)), Vector((-0.01, -0.05, 0.60)), Vector((-0.25, -0.06, 0.38)), b + Vector((-0.02, 0, 0.06)), b]
    return O + curva(pts, ss((f - 14) / 12)), True

LOG = []
def pose(f):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    if f >= 34:
        for n, Mb in FIM.items(): G.pose.bones[n].matrix_basis = Mb
        upd(); return {}
    # corpo (tronco, cabeça) vai da postura em pé para a do parado
    wb = ss(f / 30)
    for pb in G.pose.bones:
        if eh_braco(pb.name) or eh_perna(pb.name) or pb.name not in FIM or pb.name == "Hips": continue
        b = FIM[pb.name]
        pb.matrix_basis = Matrix.Translation(b.to_translation() * wb) @ Quaternion().slerp(b.to_quaternion(), wb).to_matrix().to_4x4()
    upd()
    G.pose.bones["Hips"].matrix_basis = Quaternion().slerp(FIM["Hips"].to_quaternion(), wb).to_matrix().to_4x4(); upd()
    Mh = Wm("Hips"); Mh.translation = quadril(f); setW("Hips", Mh)
    # o tronco vira para a bike enquanto o corpo ainda está ao lado dela (o braço esquerdo não cruza o peito)
    hx = (quadril(f) - O).x
    giro = -30.0 * ss(min(1.0, max(0.0, (hx - 0.05) / 0.20)))             # virado 30° ao lado da bike, reto com o quadril no meio
    rotW("Spine1", Quaternion(U, math.radians(giro * 0.5))); rotW("Spine2", Quaternion(U, math.radians(giro * 0.5)))
    rotW("Neck", Quaternion(U, math.radians(-giro * 0.6)))                 # a cabeça continua olhando para a frente
    info = {}
    for l in ("Left", "Right"):
        alvo, ar = pe(l, f)
        fora = L if l == "Left" else -L
        if l == "Right" and ar:
            u = (f - 14) / 12
            polo = P("RightUpLeg") + F * 0.6 + U * 0.25 - L * (0.35 * math.sin(math.pi * u))     # joelho sobe à frente e vai para a direita (lado da bike)
        else:
            polo = P(l + "UpLeg") + F * 0.6 + fora * (0.30 if l == "Right" else 0.12)   # joelho direito por fora (pedal)
        e = ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, polo)
        # pé: plano no chão (vira para a posição do parado); no ar acompanha a canela, ponta ~12° para baixo
        q0 = RF[l].to_quaternion(); q1 = PE_FIM[l].to_quaternion()
        w = 1.0 if (l == "Right" and f >= 26) or (l == "Left" and f >= 13) else (ss((f - 14) / 12) if l == "Right" else ss((f - 8) / 5) if f > 8 else 0.0)
        qf = q0.slerp(q1, w)
        if ar:
            melhor = None
            for p_ in range(-40, 81, 2):
                qq = Quaternion(EIXO, math.radians(-p_)) @ qf
                canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe_ = (qq @ PE0V[l]).normalized()
                tz = N0[l] - math.degrees(canela.angle(pe_))
                if melhor is None or abs(tz - 12) < melhor[0]: melhor = (abs(tz - 12), qq)
            qf = melhor[1]
        Mf = Wm(l + "Foot"); Rn = qf.to_matrix().to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        info[l] = round(e, 4)
    # mãos nas manoplas desde o começo (ele já está segurando a bike), pegada do parado
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        alvo = MAO_FIM[l].translation; rq = MAO_FIM[l].to_quaternion()
        abre = 0.55 * math.sin(math.pi * min(1.0, max(0.0, (f - 4) / 26))) if l == "Left" else 0.0   # cotovelo esquerdo sai das costelas quando o corpo desce e centraliza
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.35 + fora * (0.25 + abre) - F * 0.05)
        Mh2 = Wm(l + "Hand"); Rn = rq.to_matrix().to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    wd = 1.0
    for n in DEDOS:
        pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; e = FIM[n].to_euler('XYZ'); pb.rotation_euler = (e.x * wd, e.y * wd, e.z * wd)
    upd()
    return info

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for i in range(N):
    info = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    if i % 4 == 0: LOG.append(f"{i:2d} erroIK pernas {info}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = 30
print("\n".join(LOG))
