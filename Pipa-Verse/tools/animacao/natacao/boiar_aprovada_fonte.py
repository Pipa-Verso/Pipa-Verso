# Boiar parado na água ("treading water"), 05/10/2026 — natação, etapa 1. Esqueleto Genies (natacao_genies.blend, fila tools/animacao/fila_natacao).
# Corpo em pé dentro d'água, levemente inclinado para a frente, cabeça nivelada olhando para a frente, água na altura do peito.
# Pernas: pedalada alternada em elipse (bicicleta) abaixo do quadril, joelhos dobrados à frente e para fora, pé esticado
#         (tornozelo dentro da LEI: no máximo 35° para baixo / 20° para cima em relação à canela, medido em todo quadro).
# Braços: à frente, logo abaixo da linha d'água, cotovelos dobrados e abertos; mãos varrem para fora e para dentro (remada
#         de sustentação) com a palma para baixo, inclinando a palma para o lado do movimento.
# Corpo sobe e desce 2,5 cm duas vezes por ciclo (uma por pernada). Ciclo contínuo: 45 quadros a 30 fps (1,5 s).
# Grava SÓ a ação "boiar" (nova). Plano "Agua_ref" (só referência no Blender, não vai para o jogo).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
BASE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\natacao\base_genies.py"
src = open(BASE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, BASE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO, RF, ANG0 = g["O"], g["F"], g["L"], g["U"], g["EIXO"], g["RF"], g["ANG0"]
sc = bpy.context.scene
NOME = "boiar"; N = 45
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
HIP_REP = P("Hips").z; OMBRO_REP = P("LeftArm").z
TOM = 2 * math.pi
def fora(l): return L if l == "Left" else -L
def sg(l): return 1.0 if l == "Left" else -1.0

def tz(l, p):
    canela = (P(l + "Foot") - P(l + "Leg")).normalized()
    return math.degrees(canela.angle(Quaternion(EIXO, math.radians(-p)) @ F)) - ANG0

def pose(fr):
    t = fr / N
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    # ---- tronco: sobe e desce com as pernadas, inclinado 12° para a frente, gira levemente com a remada
    bob = 0.025 * math.sin(TOM * 2 * t - 0.6)
    Mh = Wm("Hips"); Mh.translation = Vector((O.x, O.y, HIP_REP + bob)); setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-12)))
    rotW("Spine1", Quaternion(U, math.radians(2.5 * math.sin(TOM * t))))
    # cabeça nivelada: o eixo do pescoço/cabeça volta para a vertical (olha para a frente, queixo fora d'água)
    for b, frac in (("Neck", 0.6), ("Head", 1.0)):
        y = (Wm(b).to_3x3() @ Vector((0, 1, 0))).normalized()
        rotW(b, Quaternion().slerp(y.rotation_difference(U), frac))
    info = {}
    # ---- pernas: pedalada em elipse (sagital + um pouco para fora), fases opostas
    for l in ("Left", "Right"):
        fase = TOM * t + (0 if l == "Left" else math.pi)
        quad = P(l + "UpLeg")
        # pé desenha um círculo abaixo e um pouco atrás do joelho: os dois joelhos ficam dobrados o tempo todo (nunca esticam)
        alvo = quad - U * 0.50 + F * (-0.02 + 0.11 * math.cos(fase)) + U * (0.09 * math.sin(fase)) + fora(l) * (0.10 + 0.05 * math.sin(fase + 0.8))
        polo = quad + F * 0.55 + fora(l) * 0.55 + U * 0.05                       # joelhos para a frente e abertos
        ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, polo)
        # pé esticado (relaxado na água): tornozelo -24° com variação suave, nunca fora de -35..+20
        desejado = -24 + 6 * math.sin(fase + 1.2)
        p = 0.0
        for _ in range(200):
            Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
            Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
            a = tz(l, p)
            if abs(a - desejado) < 0.6: break
            p += 0.5 if a > desejado else -0.5
        info[l] = round(tz(l, p), 1)
    # ---- braços: remada de sustentação logo abaixo da água, à frente do peito
    agua = OMBRO_REP - 0.10 + bob
    for l in ("Left", "Right"):
        fase = TOM * 2 * t + (0 if l == "Left" else 0.0)       # as duas mãos juntas, para fora e para dentro (simétrico)
        ombro = P(l + "Arm")
        lat = 0.17 + 0.11 * math.sin(fase)                      # mão abre/fecha a partir da linha do ombro (sempre fora do corpo)
        alvo = Vector((ombro.x, ombro.y, agua - 0.06)) + F * (0.26 - 0.03 * math.sin(fase)) + fora(l) * lat
        polo = ombro + fora(l) * 0.55 - U * 0.12 - F * 0.10                     # cotovelo aberto para o lado, um pouco abaixo
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        # palma para baixo, inclinada ~25° para o lado do movimento (borda que lidera um pouco mais alta)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        Mh2 = Wm(l + "Hand"); pal = Mh2.to_3x3() @ Vector((0, 0, 1))      # eixo Z local da mão = palma (medido nos dedos/polegar)
        alvo_n = (-U + fora(l) * (0.45 * math.cos(fase))).normalized()      # palma para baixo, inclina para o lado da varredura
        pal_p = (pal - ante * pal.dot(ante)).normalized(); alvo_p = (alvo_n - ante * alvo_n.dot(ante)).normalized()
        if pal_p.length > 0.1 and alvo_p.length > 0.1: rotW(l + "Hand", pal_p.rotation_difference(alvo_p))
        info[l + "M"] = round((P(l + "Hand") - alvo).length, 3)
    upd()
    return info

# ---- grava
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []
for fr in range(N):
    info = pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    LOG.append(f"{fr:2d} tornozelo E {info['Left']} D {info['Right']}  erro mão E {info['LeftM']} D {info['RightM']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
# plano de água de referência (só Blender)
ag = bpy.data.objects.get("Agua_ref")
if ag is None:
    me = bpy.data.meshes.new("Agua_ref"); s_ = 1.6
    me.from_pydata([(-s_, -s_, 0), (s_, -s_, 0), (s_, s_, 0), (-s_, s_, 0)], [], [(0, 1, 2, 3)])
    ag = bpy.data.objects.new("Agua_ref", me); sc.collection.objects.link(ag)
    m = bpy.data.materials.new("Agua_ref"); m.diffuse_color = (0.15, 0.4, 0.6, 0.45); me.materials.append(m)
ag.location = (O.x, O.y, OMBRO_REP - 0.10)
tzs = [float(x.split("E ")[1].split(" D")[0]) for x in LOG] + [float(x.split(" D ")[1].split()[0]) for x in LOG]
print(NOME, N, "quadros; tornozelo min %.1f max %.1f (LEI -35..+20)" % (min(tzs), max(tzs))); print("\n".join(LOG[::5]))
