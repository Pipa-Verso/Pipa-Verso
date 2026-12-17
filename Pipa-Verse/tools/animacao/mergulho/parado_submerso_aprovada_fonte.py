# Parado submerso / pairar (06/10/2026) — natação, etapa 7 (pedido do Eduardo: ficar embaixo d'água para pegar coisas no fundo).
# Ciclo de 1,6 s (48 quadros), no lugar, ~1 m abaixo da linha d'água do nado: corpo inclinado 60° para a frente (olha para
# a frente/fundo), mãos remando devagar na frente do peito (abre e fecha 2 vezes por ciclo, palma para baixo inclinada para o
# lado do movimento — a mesma remada de sustentação do boiar, agora embaixo d'água), pernada de rã lenta e curta.
# Reaproveita as funções do afundar_aprovada_fonte (mesmo esqueleto, IK, tornozelo pela LEI). Grava SÓ a ação "parado_submerso".
import bpy, math
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\mergulho\afundar_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---------------------------------------------------------------- grava")]
g = {"__name__": "__fonte__"}; exec(compile(src, FONTE, "exec"), g)
G, P, Wm, U, O = g["G"], g["P"], g["Wm"], g["U"], g["O"]
from mathutils import Vector
NOME = "parado_submerso"; FPS = 30; CIC = 1.6; N = int(CIC * FPS)
PROF = 1.0; LEGA = g["LEGA"]
g["T_BL"] = -1.0; g["T_RETA"] = -1.0
g["PHI"] = [(0.0, 60.0), (0.4, 62.0), (0.8, 60.0), (1.2, 58.0), (1.6, 60.0)]
g["CAB"] = [(0.0, -12.0), (1.6, -12.0)]                          # olha para a frente
g["ARCO"] = [(0.0, 3.0), (1.6, 3.0)]
g["fase"] = lambda t: (t % CIC) / CIC
# mãos (A = para a cabeça, B = para o lado do peito, f = para fora), em relação ao ombro: remada na frente do peito
def mao(fo): return (0.15, 0.27, fo)                                 # mãos à frente, na altura do peito
g["MAO_K"] = [(0.00, mao(0.10)), (0.25, mao(0.27)), (0.50, mao(0.10)), (0.75, mao(0.27)), (1.00, mao(0.10))]
g["POLO_K"] = [(0.0, (-0.10, -0.05, 0.45)), (1.0, (-0.10, -0.05, 0.45))]
phi = math.radians(60); baixo = (-math.cos(phi), math.sin(phi))   # "para baixo" no referencial do corpo (A, B)
def palma(lado): return (baixo[0], baixo[1], 0.45 * lado)         # palma para baixo, inclinada para o lado do movimento
g["PALMA_K"] = [(0.00, palma(1)), (0.125, palma(1)), (0.25, palma(-1)), (0.375, palma(-1)), (0.50, palma(1)), (0.625, palma(1)),
                (0.75, palma(-1)), (0.875, palma(-1)), (1.00, palma(1))]
# pernada de rã lenta e curta (um pouco de joelho dobrado sempre)
RETA = (-LEGA * 0.985, 0.0, -0.010)                            # igual à perna reta da fonte (sem salto na emenda)
g["PERNA_K"] = [(0.00, RETA), (0.35, (-0.47, -0.10, 0.08)), (0.62, (-0.56, -0.03, 0.17)), (0.85, RETA), (1.00, RETA)]
g["PF_K"] = [(0.00, (30.0,)), (0.35, (0.0,)), (0.62, (-10.0,)), (0.85, (30.0,)), (1.00, (30.0,))]
sc = bpy.context.scene; MESH = bpy.data.objects["Default"]
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
# a pose do afundar só usa as chaves de perna/pé com u > 0,68: aqui a pernada é o ciclo inteiro -> mapeia u para 0,68..1
fase_ciclo = g["fase"]
def pose_pairar(fr, hip):
    t = fr / FPS; u = fase_ciclo(t)
    g["fase"] = lambda _t: u
    pk, fk = g["PERNA_K"], g["PF_K"]
    # chaves de perna comprimidas para 0,68..1 (u_p) e mãos no ciclo inteiro (u)
    g["PERNA_K"] = [(0.68 + 0.32 * a, v) for a, v in PERNA_ORIG]; g["PF_K"] = [(0.68 + 0.32 * a, v) for a, v in PF_ORIG]
    up = 0.68 + 0.32 * u
    mk, pok, pak = g["MAO_K"], g["POLO_K"], g["PALMA_K"]
    g["MAO_K"] = [(0.68 + 0.32 * a, v) for a, v in MAO_ORIG]; g["POLO_K"] = [(0.68 + 0.32 * a, v) for a, v in POLO_ORIG]
    g["PALMA_K"] = [(0.68 + 0.32 * a, v) for a, v in PALMA_ORIG]
    g["fase"] = lambda _t: up
    r = g["pose"](fr, hip)
    g["fase"] = fase_ciclo
    return r
PERNA_ORIG, PF_ORIG, MAO_ORIG, POLO_ORIG, PALMA_ORIG = g["PERNA_K"], g["PF_K"], g["MAO_K"], g["POLO_K"], g["PALMA_K"]
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]
TZS = []; ROT = []
for fr in range(N + 1):
    t = fr / FPS
    hip = Vector((O.x, O.y, g["AGUA"] - PROF + 0.015 * math.sin(2 * math.pi * t / CIC * 2 - 0.5)))
    info, A = pose_pairar(fr, hip)
    ROT.append({b: Wm(b).to_quaternion() for b in OSSOS})
    if fr == N: break
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    TZS += [info["Left"], info["Right"]]
pico = []
for b in OSSOS:
    w = []
    for i in range(N):
        d = ROT[i + 1][b] @ ROT[i][b].inverted(); ax, an = d.to_axis_angle(); an = an if an <= math.pi else an - 2 * math.pi
        w.append(ax * math.degrees(an))
    ac = [((w[(i + 1) % N] - w[i]).length, (i + 1) % N) for i in range(N)]
    pico.append((round(max(ac)[0], 1), max(ac)[1], b))
pico.sort(reverse=True)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros (laço de %.1f s); quadril %.2f m abaixo d'água" % (CIC, PROF))
print("tornozelo real (+ = ponta para baixo) min %.1f max %.1f (LEI -20..+35)" % (min(TZS), max(TZS)))
print("tremor (com a emenda do laço):", pico[:6])
