# Nado crawl, 05/10/2026 — natação, etapa 2 (depois do boiar_APROVADA). Esqueleto Genies (natacao_genies.blend, fila tools/animacao/fila_natacao).
# Corpo deitado na superfície (costas logo abaixo da linha d'água), rolando ±35° no próprio eixo com as braçadas.
# Braços alternados (meio ciclo de defasagem): entrada à frente do ombro, braço estendido -> pegada -> puxada por baixo do
#   corpo com o cotovelo alto -> empurrada até a coxa -> saída -> recuperação por cima da água com o cotovelo alto e dobrado.
# Pernas: batida alternada curta (3 por perna por ciclo), quase esticadas, joelho dobra pouco; pé esticado dentro da LEI
#   do tornozelo (no máximo 35° para baixo em relação à canela; medido em todo quadro).
# Cabeça SEMPRE fora d'água (05/10, Eduardo: "vai matar o jogador afogado assim"): tronco mais inclinado (peito alto),
#   pescoço estendido, rosto olhando para a frente; o ponto mais baixo do rosto é medido na malha em todo quadro.
# 42 quadros a 30 fps (1,4 s), contínuo. Grava SÓ a ação "nadar" (nova). Plano "Agua_ref" só como referência.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
BASE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\natacao\base_genies.py"
src = open(BASE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, BASE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]; curva = g["curva"]
O, F, L, U, EIXO, RF, ANG0, LEG = g["O"], g["F"], g["L"], g["U"], g["EIXO"], g["RF"], g["ANG0"], g["LEG"]
sc = bpy.context.scene
NOME = "nadar"; N = 42; TOM = 2 * math.pi
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
HIP_REP = P("Hips").z
BAIXA = globals().get("BAIXA", -0.10)                  # quanto o corpo desce além do padrão (ajustado pela medida do queixo)
AGUA = HIP_REP + 0.10                     # linha d'água: as costas ficam logo abaixo
def fora(l): return L if l == "Left" else -L
def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)

def tz(l, p):
    canela = (P(l + "Foot") - P(l + "Leg")).normalized()
    return math.degrees(canela.angle(Quaternion(EIXO, math.radians(-p)) @ F)) - ANG0

# trajeto da mão (relativo ao ombro, no referencial da água: F para a frente, U para cima, fora = lado do braço)
# s = fase do braço (0 = entrada na água); 0..0.58 debaixo d'água, 0.58..1 recuperação por cima
def mao(s, ombro, l):
    f = fora(l)
    E = ombro + F * 0.46 - U * 0.08 + f * 0.11                     # entrada na linha do ombro (não perto da cabeça), mão afunda pouco
    C = ombro + F * 0.36 - U * 0.22 + f * 0.05                     # pegada (cotovelo começa a dobrar)
    M = ombro + F * 0.08 - U * 0.26 - f * 0.05                     # puxada: mão por baixo do peito, cotovelo dobrado ~100°
    Pp = ombro - F * 0.28 - U * 0.17 + f * 0.09                    # empurrada até o lado da coxa (sem encostar)
    X = ombro - F * 0.38 - U * 0.01 + f * 0.16                     # saída ao lado do quadril
    R1 = ombro - F * 0.14 + U * 0.05 + f * 0.22                    # recuperação: mão baixa, rente à água; o cotovelo é que sobe
    R2 = ombro + F * 0.24 + U * 0.03 + f * 0.19
    if s < 0.58:
        return curva([E, C, M, Pp, X], ss(s / 0.58) * 0.25 + (s / 0.58) * 0.75), "puxa", s / 0.58
    u = (s - 0.58) / 0.42
    return curva([X, R1, R2, E], u), "volta", u

def pose(fr):
    t = fr / N
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    # ---- corpo deitado: quadril no nível das costas, tronco para a frente; rolamento ±35° (direita afunda quando o braço direito puxa)
    roll = 35.0 * math.sin(TOM * t)
    ond = 0.02 * math.sin(TOM * 2 * t)
    Mh = Wm("Hips"); Mh.translation = Vector((O.x, O.y, AGUA - 0.13 - BAIXA + ond)); setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-72)))                     # peito mais alto que o quadril (cabeça fora d'água)
    rotW("Hips", Quaternion(F, math.radians(roll * 0.6)))
    rotW("Spine1", Quaternion(F, math.radians(roll * 0.4)))
    # ---- cabeça SEMPRE fora d'água (pedido do Eduardo): pescoço estendido, rosto olhando para a frente, quase sem girar com o corpo
    alvo_c = (U * 0.92 + F * 0.38).normalized()
    for b, frac in (("Neck", 0.55), ("Head", 1.0)):
        y = (Wm(b).to_3x3() @ Vector((0, 1, 0))).normalized()
        rotW(b, Quaternion().slerp(y.rotation_difference(alvo_c), frac))
    rotW("Head", Quaternion(U, math.radians(-roll * 0.15)))
    info = {}
    # ---- braços (direito começa a puxar em t=0, esquerdo meio ciclo depois)
    for l, fase0 in (("Right", 0.0), ("Left", 0.5)):
        s = (t + fase0) % 1.0
        ombro = P(l + "Arm")
        alvo, est, u = mao(s, ombro, l)
        if est == "puxa": polo = ombro + fora(l) * 0.45 + U * 0.20 + F * 0.10   # cotovelo alto e aberto na puxada
        else: polo = ombro + U * 0.55 + fora(l) * 0.15 - F * 0.05              # cotovelo bem alto na recuperação
        e = ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        # palma (eixo Z local = palma): para trás na puxada, para dentro/trás na recuperação, para baixo-fora na entrada
        if est == "puxa": alvo_n = (-F * 0.85 - U * 0.5 - fora(l) * 0.1).normalized()
        else: alvo_n = (-fora(l) * 0.6 - F * 0.5 - U * (0.2 + 0.8 * ss((u - 0.7) / 0.3))).normalized()
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        pal = Wm(l + "Hand").to_3x3() @ Vector((0, 0, 1))
        pal_p = (pal - ante * pal.dot(ante)); alvo_p = (alvo_n - ante * alvo_n.dot(ante))
        if pal_p.length > 0.05 and alvo_p.length > 0.05: rotW(l + "Hand", pal_p.normalized().rotation_difference(alvo_p.normalized()))
        info[l + "M"] = (est, round(e, 3))
    # ---- pernas: batida alternada, 3 por perna por ciclo
    for l in ("Left", "Right"):
        fase = TOM * 3 * t + (0 if l == "Left" else math.pi)
        quad = P(l + "UpLeg")
        alvo = quad - F * (0.93 * LEG - 0.03 * math.cos(fase)) + U * (0.10 * math.sin(fase)) + fora(l) * 0.02
        polo = quad - F * 0.4 - U * 0.6                                            # joelho dobra para baixo (pé sobe na volta)
        ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, polo)
        desejado = -32 + 2 * math.sin(fase)                                         # pé esticado, nunca além de -35
        p = 0.0
        for _ in range(300):
            Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
            Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
            a = tz(l, p)
            if abs(a - desejado) < 0.6: break
            p += 0.5 if a > desejado else -0.5
        info[l] = round(tz(l, p), 1)
    upd()
    return info

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []; tzs = []; ROSTO = []
for fr in range(N):
    info = pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    tzs += [info["Left"], info["Right"]]
    dg = bpy.context.evaluated_depsgraph_get(); ro = bpy.data.objects["unified-face"]; mr = ro.evaluated_get(dg).to_mesh()
    rosto_min = min((ro.matrix_world @ v.co).z for v in mr.vertices) - AGUA; ro.evaluated_get(dg).to_mesh_clear(); ROSTO.append(rosto_min)
    LOG.append(f"{fr:2d} tornozelo E {info['Left']} D {info['Right']}  mão E {info['LeftM']} D {info['RightM']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
ag = bpy.data.objects.get("Agua_ref")
if ag: ag.location = (O.x, O.y, AGUA)
print(NOME, N, "quadros; tornozelo min %.1f max %.1f (LEI -35..+20); rosto acima d'água: min %.1f cm max %.1f cm" % (min(tzs), max(tzs), min(ROSTO) * 100, max(ROSTO) * 100)); print("\n".join(LOG[::6]))
