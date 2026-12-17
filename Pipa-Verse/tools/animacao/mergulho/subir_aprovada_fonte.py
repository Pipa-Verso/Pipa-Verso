# Subir à tona (06/10/2026) — natação, etapa 6. Começa na flecha do nadar_submerso_APROVADA (quadril 0,65 m abaixo da
# linha d'água do nado) -> olha para cima, o corpo inclina para a superfície -> uma braçada de peito + pernada de rã (as
# aprovadas) empurrando ao longo do eixo do corpo, agora para cima -> empuxo do corpo (pulmão cheio) ajuda -> a cabeça sai
# d'água -> termina EXATAMENTE no quadro 0 do boiar_APROVADA (mistura osso a osso no fim; quadril vai para a altura do boiar,
# 0,262 m abaixo d'água). Física por quadro igual à do afundar_APROVADA. Grava SÓ a ação "subir" (nova).
import bpy, math
from mathutils import Vector, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\mergulho\afundar_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---------------------------------------------------------------- grava")]
g = {"__name__": "__fonte__"}; exec(compile(src, FONTE, "exec"), g)
G, P, Wm, U, F, O, ss, upd, setW = g["G"], g["P"], g["Wm"], g["U"], g["F"], g["O"], g["ss"], g["upd"], g["setW"]
NOME = "subir"; FPS = 30; T_FIM = 2.0; N = int(T_FIM * FPS) + 1
AGUA = g["AGUA"]; PROF0 = 0.65
T_B0, T_MIX = 0.20, 1.30                                      # braçada começa; mistura com o boiar começa (dura até o fim)
g["T_BL"] = -1.0; g["T_RETA"] = -1.0
g["PHI"] = globals().get("PHI", [(0.0, 89.0), (0.20, 88.0), (0.55, 74.0), (0.95, 52.0), (1.30, 38.0), (1.6, 30.0), (2.0, 20.0)])
g["CAB"] = globals().get("CAB", [(0.0, -4.0), (0.25, -8.0), (0.65, -28.0), (1.1, -32.0), (1.5, -20.0), (2.0, -8.0)])   # olha para a superfície
g["ARCO"] = [(0.0, 2.0), (0.6, 8.0), (1.2, 6.0), (2.0, 0.0)]
# corpo quase em pé no fim: as mãos param na frente do peito (fim da recolhida, u 0,88) em vez de esticar acima da cabeça
for k in ("MAO_K", "POLO_K", "PALMA_K"):
    lst = [c for c in g[k] if c[0] <= 0.88]; g[k] = lst + [(1.0, lst[-1][1])]
g["fase"] = lambda t: min(1.0, (t - T_B0) / 1.2) if t >= T_B0 else None      # depois da braçada fica no fim dela
# quadro 0 do boiar_APROVADA (pose por osso + quadril no mundo, com a linha d'água do boiar trazida para a do nado)
G.animation_data.action = bpy.data.actions["boiar_APROVADA"]; bpy.context.scene.frame_set(0); upd()
BOIA0 = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in G.pose.bones if not pb.name.endswith("Bind")}
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); OMBRO_REP = P("LeftArm").z
G.animation_data.action = bpy.data.actions["boiar_APROVADA"]; bpy.context.scene.frame_set(0); upd()
HIP_BOIA = P("Hips") - U * ((OMBRO_REP - 0.10) - AGUA)       # mesmo quadril em relação à água do boiar
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
sc = bpy.context.scene; MESH = bpy.data.objects["Default"]
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]
hip = Vector((O.x, O.y, AGUA - PROF0)); vel = F * 0.9           # velocidade do nado submerso
F_BOIA = 0.04; SUB = 10; dt = 1.0 / (FPS * SUB)
LOG = []; TZS = []; ROT = []; ROSTO = None
for fr in range(N):
    t = fr / FPS
    w = ss((t - T_MIX) / (T_FIM - T_MIX))
    hip_q = hip.lerp(Vector((hip.x, hip.y, HIP_BOIA.z)), w)        # só a altura vai para a do boiar; segue onde está
    info, A = g["pose"](fr, hip_q)
    if w > 0:                                                  # mistura com o quadro 0 do boiar
        for pb in G.pose.bones:
            if pb.name not in BOIA0: continue
            pb.rotation_quaternion = pb.rotation_quaternion.copy().slerp(BOIA0[pb.name][1], w)
        upd(); Mh = Wm("Hips"); Mh.translation = hip_q; setW("Hips", Mh)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    TZS += [round(g["pf"]("Left"), 1), round(g["pf"]("Right"), 1)]; ROT.append({b: Wm(b).to_quaternion() for b in OSSOS})
    fo = g["fora_dagua"]()
    dg = bpy.context.evaluated_depsgraph_get(); ro = bpy.data.objects["unified-face"]; mr = ro.evaluated_get(dg).to_mesh()
    rosto = max((ro.matrix_world @ v.co).z for v in mr.vertices) - AGUA; ro.evaluated_get(dg).to_mesh_clear()
    if ROSTO is None and rosto > 0: ROSTO = fr
    LOG.append(f"{fr:3d} quadril f {(hip_q - O).dot(F):+.2f} z {hip_q.z - AGUA:+.2f}  topo da cabeça {rosto:+.2f}  fora {fo * 100:3.0f}%  v {vel.length:.2f}  mistura {w:.2f}")
    u = g["fase"](t)
    for _ in range(SUB):                                       # física (como no afundar): empuxo x peso, arrasto, braçada
        acc = U * (g["GRAV"] * (F_BOIA - fo) / (1.0 - F_BOIA))
        if acc.z > 0: acc *= max(0.15, 1.0 - max(0.0, AGUA - hip.z) / 0.6)
        s = vel.length
        if s > 1e-6:
            al = abs(vel.normalized().dot(A)); k = g["KD"] * al + g["KD_LADO"] * (1 - al)
            if u is not None: k *= g["arrasto_extra"](u)
            acc -= vel * (k * s)
        if u is not None: acc += A * g["empuxo_nado"](u)
        if fo > 0.02: vel.z = min(vel.z, 0.8)                   # saindo d'água: não pula para fora
        vel = vel + acc * dt
        if fo < 0.02:
            vel = vel.length * vel.normalized().slerp(A, min(1.0, dt / 0.3))
        hip = hip + vel * dt
pico = []
for b in OSSOS:
    ws = []
    for i in range(N - 1):
        d = ROT[i + 1][b] @ ROT[i][b].inverted(); ax, an = d.to_axis_angle(); an = an if an <= math.pi else an - 2 * math.pi
        ws.append(ax * math.degrees(an))
    ac = [((ws[i + 1] - ws[i]).length, i + 1) for i in range(len(ws) - 1)]
    pico.append((round(max(ac)[0], 1), max(ac)[1], b))
pico.sort(reverse=True)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros; cabeça sai d'água no quadro", ROSTO, "; quadril do boiar no fim: %.3f abaixo d'água" % (AGUA - HIP_BOIA.z))
print("tornozelo real (+ = ponta para baixo) min %.1f max %.1f (LEI -20..+35)" % (min(TZS), max(TZS)))
print("tremor:", pico[:6])
print("\n".join(LOG[::3]))
