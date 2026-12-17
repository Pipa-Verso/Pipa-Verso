# MORADOR 1 — ENCOLHER DE MEDO / SE PROTEGER DO CARRO (cower + brace) — 16/10/2026
# Referência: GTA IV amb@flee.wad / stand_into_ball (230 q, 30 fps) — fases medidas na ficha (referencia/gta4_anim/reacoes_npc.json):
#   q0-4 antecipação (pelve desce 2 cm, cotovelos começam a dobrar), q4-17 encolhe (pico de velocidade no q8, mão D a mais rápida,
#   q17 bola: pelve 0,497/0,92 = 54% da altura de pé, tronco 49°, coluna 36°, pescoço −30°, cotovelos 135°, ombros 70–84°),
#   segura encolhido, depois levanta (recuperação) e volta à pose de pé.
# Nossa versão (100 q = 3,3 s): mesmas fases e tempos do encolher (q0-17); segura respirando devagar (q17-56, sem tremor),
#   espia por cima do braço (q56-64: a CABEÇA sobe antes do corpo), levanta (q64-90) e assenta na pose de pé APROVADA (q90-99).
#   Corpo vivo: o pé E abre um passo curto para a base (q6-11) e volta ao levantar (q66-72); peso vai para o lado e volta;
#   a cabeça olha para a ameaça (q2-6) antes de esconder.
# Leis: pelve da bola a 0,47 m (joelho ≤ 140°), calcanhar sobe só até o tornozelo ≤ 17° p/ cima; Biomecanica no conferidor.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
LIB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_corpo.py"
exec(compile(open(LIB, encoding="utf-8").read(), LIB, "exec"), globals())
LIBB = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_braco.py"
exec(compile(open(LIBB, encoding="utf-8").read(), LIBB, "exec"), globals())
NOME = "encolher_medo"
N = 100

# ---------------------------------------------------------------- roteiro (deltas sobre a pose de pé APROVADA)
HZ = [(0, HZ_FIM), (4, HZ_FIM - 0.02), (10, 0.60), (17, 0.468), (22, 0.478), (56, 0.478), (64, 0.50), (74, 0.62), (84, 0.705),
      (92, HZ_FIM), (99, HZ_FIM)]
QF = [(0, 0.0), (4, 0.0), (10, -0.04), (17, -0.10), (56, -0.10), (64, -0.09), (74, -0.05), (84, -0.012), (92, 0.0), (99, 0.0)]
HL = [(0, 0.0), (5, 0.006), (17, -0.006), (56, -0.006), (70, 0.008), (84, 0.003), (92, 0.0), (99, 0.0)]       # peso troca de lado
QP = [(0, 0.0), (4, -3.0), (10, -15.0), (17, -30.0), (56, -30.0), (64, -27.0), (74, -15.0), (84, -4.0), (92, 0.0), (99, 0.0)]
COL = [(0, 0.0), (4, -2.0), (10, -10.0), (17, -24.0), (56, -24.0), (62, -18.0), (74, -8.0), (84, -2.0), (92, 0.0), (99, 0.0)]
CAB = [(0, 0.0), (3, 4.0), (8, -10.0), (17, -34.0), (51, -34.0), (58, -10.0), (68, -4.0), (86, 0.0), (99, 0.0)]
VIRA = [(0, 0.0), (2, 16.0), (6, 20.0), (12, 4.0), (17, 0.0), (54, 0.0), (60, 8.0), (66, 9.0), (78, 0.0), (99, 0.0)]
GIRO = [(0, 0.0), (6, 4.0), (17, -6.0), (56, -6.0), (70, -2.0), (84, 0.0), (99, 0.0)]
OMBRO_SOBE = globals().get("P_OMBRO", 0.0)                                  # graus que a clavícula sobe no encolhido
RESP = (20.0, 56.0, 30.0)                            # respiração no encolhido: início, fim, período (q)
# braços: 0 = pose de pé, 1 = mãos protegendo a nuca/topo da cabeça, cotovelos na frente do rosto
WB = [(0, 0.0), (2, 0.0), (13, 1.0), (64, 1.0), (87, 0.0), (99, 0.0)]
# pernas: pé E abre um passo curto e volta; joelhos vão para a frente e um pouco para fora
PE_LAT = {"Left": [(0, LAT_FIM), (3, LAT_FIM), (8, LAT_FIM + 0.06), (66, LAT_FIM + 0.06), (72, LAT_FIM), (99, LAT_FIM)],
          "Right": [(0, -LAT_FIM), (99, -LAT_FIM)]}
PASSO = {"Left": [(0, 0.0), (3, 0.0), (5.5, 0.035), (8, 0.0), (66, 0.0), (69, 0.035), (72, 0.0), (99, 0.0)], "Right": [(0, 0.0), (99, 0.0)]}
ABRE = [(0, 0.0), (4, 0.0), (17, 1.0), (60, 1.0), (84, 0.0), (99, 0.0)]          # joelhos abrem no encolhido
CONT = {"LeftPe": [(0, 3), (8, 66), (72, 99)], "RightPe": [(0, 99)]}

def ss_(x): return ss(max(0.0, min(1.0, x)))
def resp(fr):
    a, b, per = RESP
    if fr <= a or fr >= b: return 0.0
    env = ss_((fr - a) / 6.0) * ss_((b - fr) / 6.0)
    return env * math.sin(2 * math.pi * (fr - a) / per)

# ---------------------------------------------------------------- pose de pé (referência para mãos e polos)
for pb in G.pose.bones: pb.matrix_basis = FIMB[pb.name].copy()
upd()
MH = Wm("Neck"); MS = Wm("Spine2")
MAO0 = {l: P(l + "Hand") for l in ("Left", "Right")}
MAO0_L = {l: MS.inverted() @ MAO0[l] for l in ("Left", "Right")}     # mão de pé presa ao peito (desce junto com o corpo)
def palma_de(l): return (rot_w(l + "Hand") @ MAO[l]["p"]).normalized()
E0_L = {l: MS.to_3x3().inverted() @ (PH(l + "HandMiddle1") - PH(l + "Hand")).normalized() for l in ("Left", "Right")}
PA0_L = {l: MS.to_3x3().inverted() @ palma_de(l) for l in ("Left", "Right")}
POLO0_L = {}
for l in ("Left", "Right"):
    cot = P(l + "ForeArm"); meio = (P(l + "Arm") + P(l + "Hand")) * 0.5
    POLO0_L[l] = MS.inverted() @ (cot + (cot - meio).normalized() * 0.25)
JOE0 = {l: P(l + "Leg") for l in ("Left", "Right")}
hpos = P("Head")
ALVO_L, DED_L, PAL_L, POLO_L = {}, {}, {}, {}
for l in ("Left", "Right"):
    fora = fora_de(l); sh = P(l + "Arm")
    pulso = hpos + F * globals().get("P_PF", 0.06) + fora * globals().get("P_PL", 0.18) + U * globals().get("P_PU", -0.10)                     # punho ao lado da orelha, antebraço cobrindo o lado da cabeça (GTA: cotovelo ~135°, ombro ~70–84°)
    dedos = (U * 0.60 - F * 0.60 - fora * 0.30).normalized()             # dedos para a nuca/topo, cada mão no seu lado
    palma = ((hpos + U * 0.06 - F * 0.04) - pulso).normalized()          # palma virada para a cabeça
    ALVO_L[l] = MH.inverted() @ pulso
    DED_L[l] = MH.to_3x3().inverted() @ dedos; PAL_L[l] = MH.to_3x3().inverted() @ palma
    POLO_L[l] = MS.inverted() @ (sh + F * 0.40 + fora * globals().get("P_CL", 0.25) + U * globals().get("P_CU", -0.30))  # cotovelo na frente do rosto (gira com o tronco)

SOBE = {}; DBG = {}
def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis = FIMB[pb.name].copy()
    upd()
    r = resp(fr)
    Mh = Wm("Hips")
    Mh.translation = Mh.translation + F * spline(QF, fr) + L * spline(HL, fr) + U * (spline(HZ, fr) + 0.004 * r - HZ_FIM)
    setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(spline(QP, fr))))
    col = spline(COL, fr) + 1.2 * r
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-col / 3)))
    eixo_t = (P("Neck") - P("Hips")).normalized()
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(eixo_t, math.radians(spline(GIRO, fr) / 3)))
    cab = spline(CAB, fr)
    rotW("Neck", Quaternion(EIXO, math.radians(cab * 0.5))); rotW("Head", Quaternion(EIXO, math.radians(cab * 0.5)))
    eixo_c = (P("Head") - P("Neck")).normalized(); vira = spline(VIRA, fr)
    rotW("Neck", Quaternion(eixo_c, math.radians(vira * 0.45))); rotW("Head", Quaternion(eixo_c, math.radians(vira * 0.55)))
    # pernas: pés plantados (o E dá um passo curto), calcanhar sobe só o necessário (tornozelo ≤ 17°)
    info = {}
    abre = suave(ABRE, fr)
    for l in ("Left", "Right"):
        fora = fora_de(l); hip = P(l + "UpLeg")
        polo = JOE0[l] + F * (0.30 + 0.25 * abre) + fora * (0.04 + 0.16 * abre) + U * 0.05   # (0,10 deixava a coxa 0,9 mm na barriga)
        b = V(X_PE + D_BOLA, spline(PE_LAT[l], fr), O.z + 0.014 + suave(PASSO[l], fr)) + U * SOBE.get((fr, l), 0.0)
        p = 0.0; a_pe = tornozelo_pitch(b, p)
        for _ in range(80):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a_pe, polo)
            if tz_de(l, p) <= 17.0 or p >= 50: break
            p += 0.5; a_pe = tornozelo_pitch(b, p)
        Rf = (Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l])
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        limitar_tornozelo(l)
        dedos_pe(l, min(p, 35))
        info[l] = round(p)
    # braços: mãos vão da pose de pé até proteger a cabeça, passando pela frente (não cortam o corpo)
    wb = suave(WB, fr)
    MHh = Wm("Neck"); MSs = Wm("Spine2")
    for l in ("Left", "Right"):                     # ombros sobem (encolher de medo + ritmo escápulo-umeral ao erguer o braço)
        if wb < 1e-4: continue
        clav = (P(l + "Arm") - P(l + "Shoulder")); up_t = (P("Neck") - P("Spine2")); upp = up_t - clav.normalized() * up_t.dot(clav.normalized())
        if upp.length > 1e-5:
            th = math.radians(OMBRO_SOBE * wb); alvo_c = clav.normalized() * math.cos(th) + upp.normalized() * math.sin(th)
            rotW(l + "Shoulder", clav.normalized().rotation_difference(alvo_c))
    MHh = Wm("Neck"); MSs = Wm("Spine2")
    for l in ("Left", "Right"):
        if wb < 1e-4: continue
        alvo = (MSs @ MAO0_L[l]).lerp(MHh @ ALVO_L[l], wb) + (F * 0.30 + fora_de(l) * 0.08) * (4 * wb * (1 - wb))   # passa pela frente, longe do peito
        wp_ = ss_(wb * 1.5)                                   # polo vai de trás (de pé) para a frente (protegendo) POR FORA do ombro:
        polo = (MSs @ POLO0_L[l]).lerp(MSs @ POLO_L[l], wp_) + fora_de(l) * 0.35 * (4 * wp_ * (1 - wp_))   # sem passar pelo eixo do braço (cotovelo não vira)
        sh_ = P(l + "Arm"); dd = alvo - sh_; R_ = BRACO0[l]["la"] + BRACO0[l]["lb"]; r0 = 0.82 * R_
        if dd.length > r0:                                   # alcance com folga suave: o braço nunca chega reto (sem virar o cotovelo de repente)
            alvo = sh_ + dd.normalized() * (r0 + 0.12 * R_ * math.tanh((dd.length - r0) / (0.12 * R_)))
        la_, lb_ = BRACO0[l]["la"], BRACO0[l]["lb"]; rmin = math.sqrt(la_ * la_ + lb_ * lb_ - 2 * la_ * lb_ * math.cos(math.radians(180 - 132)))
        r1 = rmin + 0.035; dd = alvo - sh_
        if dd.length < r1:                                   # cotovelo dobra no máximo ~132°: punho nunca mais perto do ombro do que isso (sem travar no limite)
            alvo = sh_ + dd.normalized() * (r1 - 0.035 * math.tanh((r1 - dd.length) / 0.035))
        DBG[(fr, l)] = (alvo.copy(), polo.copy(), wb)
        braco_ik(l, alvo, polo)
        R3 = MSs.to_3x3(); H3 = MHh.to_3x3()
        e_ = (R3 @ E0_L[l]).normalized().lerp((H3 @ DED_L[l]).normalized(), wb)
        pa_ = (R3 @ PA0_L[l]).normalized().lerp((H3 @ PAL_L[l]).normalized(), wb)
        mao_orientar(l, e_, pa_)
        for d in ("Index", "Middle", "Ring", "Pinky"):          # dedos levemente curvados sobre a cabeça
            for k, ang in ((1, 12), (2, 18), (3, 10)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
                e = FIMB[pb.name].to_euler('XYZ'); pb.rotation_euler = (e.x * (1 - wb) + math.radians(ang) * wb, e.y * (1 - wb), e.z * (1 - wb))
        upd()
        k = 1.0 - ss_(wb / 0.15)                                   # perto da pose de pé o braço volta a ser o APROVADO (sem salto)
        if k > 0:
            for pb in G.pose.bones:
                if pb.name.startswith(l + ("Arm", "ForeArm", "Hand")[0]) or pb.name.startswith(l + "ForeArm") or pb.name.startswith(l + "Hand"):
                    A_ = pb.matrix_basis; B_ = FIMB[pb.name]; la_, ra_, sa_ = A_.decompose(); lb_, rb_, sb_ = B_.decompose()
                    pb.matrix_basis = Matrix.LocRotScale(la_.lerp(lb_, k), ra_.slerp(rb_, k), sa_.lerp(sb_, k))
            upd()
    return info

if globals().get("PROVA"):
    import numpy as _np
    raise SystemExit
# ---------------------------------------------------------------- contato dos pés na MALHA (sobe/desce o alvo até encostar)
def no_chao(l, fr): return any(a <= fr <= b for a, b in CONT[l + "Pe"]) and suave(PASSO[l], fr) < 1e-4
for volta in range(2):
    for fr in range(N):
        pose(fr); vs, _, fv, _ = malha()
        for l in ("Left", "Right"):
            dm = CHAO - min_z(vs, fv, partes=PES_M[l])
            if dm > 0 or no_chao(l, fr): SOBE[(fr, l)] = SOBE.get((fr, l), 0.0) + dm
    for l in ("Left", "Right"):
        sv = [SOBE.get((f, l), 0.0) for f in range(N)]
        sv = [(sv[max(0, i - 1)] + sv[i] + sv[min(N - 1, i + 1)]) / 3 if not no_chao(l, i) else sv[i] for i in range(N)]
        for f in range(N): SOBE[(f, l)] = sv[f]

# ---------------------------------------------------------------- grava
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []
for fr in range(N):
    info = pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    if fr % 6 == 0 or fr in (17, 56, 64):
        vs, _, fv, _ = malha()
        LOG.append(f"{fr:3d} pelve {round(P('Hips').z, 3)} calcanhar E {info['Left']}° D {info['Right']}°  pé E {round((min_z(vs, fv, partes=PES_M['Left']) - CHAO) * 1000, 1)} mm"
                   f"  pé D {round((min_z(vs, fv, partes=PES_M['Right']) - CHAO) * 1000, 1)} mm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros"); print("\n".join(LOG))
