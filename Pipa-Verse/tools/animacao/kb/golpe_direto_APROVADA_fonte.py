# Golpes de luta estilo GTA V + mecânica de kickboxing (06/10/2026). Pedido do Eduardo: "os socos e chutes precisam ser
# muito mais violentos". Cada golpe sai da guarda aprovada (kb_guarda_APROVADA, quadro 0) e volta para ela.
# Estrutura de todo golpe: CARGA (abaixa e enrola o tronco para o lado contrário) -> EXPLOSÃO em 2-3 q (pé empurra,
# quadril abre, ombro vem 1-2 q depois) -> IMPACTO com o peso dentro do golpe (passo de avanço, cabeça fora da linha,
# punho além do alvo) -> VOLTA à guarda. Números da pesquisa: jab = tronco ~43° (aqui 40°, mais avanço), etc.
# GOLPE (global): "jab". Gera a ação "kb_<GOLPE>".
import bpy, math
from mathutils import Vector
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/kb/"
g = {"__name__": "kb_base"}
exec(compile(open(B + "base_luta.py", encoding="utf-8").read(), B + "base_luta.py", "exec"), g)
G = g["G"]; P = g["P"]; pose = g["pose"]; spline = g["spline"]; upd = g["upd"]
O, F, L, U = g["O"], g["F"], g["L"], g["U"]
sc = bpy.context.scene
GOLPE = globals().get("GOLPE", "jab")
G.animation_data.use_nla = False   # a sequência de mostrar (NLA) não pode mexer nos ossos durante o cálculo
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
ALC = {l: (P(l + "ForeArm") - P(l + "Arm")).length + (P(l + "Hand") - P(l + "ForeArm")).length for l in ("Left", "Right")}
def fora_de(l): return L if l == "Left" else -L

if GOLPE == "jab":
    # v2 (06/10): "muito mais violento" — avanço 20 cm, corpo 18 cm à frente e 18° dentro do golpe, ombro gira 50°,
    # explosão em 2 q (impacto no q5), segura 2 q e volta
    N = 18
    C = dict(
        hf=[(0, 0.0), (3, -0.03), (5, 0.17), (7, 0.18), (12, 0.05), (17, 0.0)],
        hz=[(0, 0.0), (3, -0.025), (5, -0.05), (8, -0.04), (12, -0.015), (17, 0.0)],
        gq=[(0, 0.0), (3, 9.0), (4.5, -18.0), (7, -20.0), (12, -5.0), (17, 0.0)],     # quadril abre primeiro
        gs=[(0, 0.0), (3, 14.0), (5, -48.0), (7, -50.0), (12, -10.0), (17, 0.0)],    # ombro esquerdo vem logo depois
        inc=[(0, 0.0), (3, -3.0), (5, 17.0), (7, 18.0), (12, 5.0), (17, 0.0)],
        lado=[(0, 0.0), (5, -8.0), (9, -4.0), (17, 0.0)],                            # cabeça sai da linha
    )
    PES = {"Left": dict(f=[(0, 0.0), (2, 0.0), (4.5, 0.20), (8, 0.20), (13, 0.03), (17, 0.0)],
                        z=[(0, 0.0), (2, 0.0), (3.2, 0.04), (4.5, 0.0), (8, 0.0), (10.5, 0.035), (13, 0.0), (17, 0.0)]),
           "Right": dict(f=[(0, 0.0), (5, 0.07), (8, 0.08), (13, 0.02), (17, 0.0)],
                         p=[(0, 0.0), (3, 10.0), (5, 34.0), (8, 32.0), (13, 6.0), (17, 0.0)])}
    SOCO = {"Left": dict(w=[(0, 0.0), (3, 0.0), (5, 1.0), (7, 1.0), (11, 0.3), (14, 0.0), (17, 0.0)],
                         dir=(F + U * 0.10 - L * 0.06), palma="baixo")}
    # mão de trás guarda o queixo e acompanha o rosto que gira e avança (senão o rosto entra nela)
    GUARDA_SEGUE = {"Right": [(0, 0.0), (3, 0.0), (5, 0.11), (8, 0.11), (13, 0.0), (17, 0.0)]}

elif GOLPE == "direto":
    # direto de trás (mão direita), mesmo nível de violência do jab aprovado: carga enrolando para a esquerda, pé de trás
    # gira 50° no metatarso com o calcanhar alto, quadril 28° e ombros 65° (pesquisa: 73° no profissional), passo curto
    # do pé da frente, corpo 18 cm à frente, inclinado e baixo; mão da frente volta ao queixo
    N = 20
    C = dict(
        hf=[(0, 0.0), (3, -0.04), (6, 0.17), (8, 0.18), (14, 0.05), (19, 0.0)],
        hz=[(0, 0.0), (3, -0.03), (6, -0.06), (9, -0.045), (14, -0.015), (19, 0.0)],
        gq=[(0, 0.0), (3, -8.0), (5, 20.0), (8, 22.0), (14, 5.0), (19, 0.0)],       # quadril dispara primeiro
        gs=[(0, 0.0), (3, -12.0), (6, 43.0), (8, 45.0), (14, 9.0), (19, 0.0)],      # ombros: ~65° no total (pesquisa 73°)
        inc=[(0, 0.0), (3, -3.0), (6, 18.0), (8, 19.0), (14, 5.0), (19, 0.0)],
        lado=[(0, 0.0), (6, 7.0), (10, 3.0), (19, 0.0)],
    )
    PES = {"Left": dict(f=[(0, 0.0), (1, 0.0), (5, 0.10), (9, 0.10), (14, 0.02), (19, 0.0)],
                        z=[(0, 0.0), (1, 0.0), (3, 0.03), (5, 0.0), (9, 0.0), (11.5, 0.025), (14, 0.0), (19, 0.0)]),
           "Right": dict(f=[(0, 0.0), (6, 0.06), (9, 0.07), (14, 0.02), (19, 0.0)],
                         p=[(0, 0.0), (3, 9.0), (6, 52.0), (9, 48.0), (12, 33.0), (16, 12.0), (19, 0.0)],
                         y=[(0, 0.0), (2, 4.0), (6, 46.0), (9, 46.0), (15, 8.0), (19, 0.0)])}
    SOCO = {"Right": dict(w=[(0, 0.0), (3, 0.0), (6, 1.0), (8, 1.0), (12, 0.3), (15, 0.0), (19, 0.0)],
                          dir=(F + U * 0.16 + L * 0.13), palma="baixo")}
    GUARDA_SEGUE = {"Left": [(0, 0.0), (3, 0.0), (6, 0.10), (9, 0.10), (14, 0.0), (19, 0.0)]}
    GS_FORA = 0.5
    OLHAR = True

def canais(fr):
    X = {"fase": 0, "olhar": globals().get("OLHAR", False)}
    for k, kn in C.items(): X[k] = spline(kn, fr)
    X["pe"] = {l: (spline(d.get("f", [(0, 0.0)]), fr), spline(d.get("l", [(0, 0.0)]), fr),
                   max(0.0, spline(d.get("z", [(0, 0.0)]), fr)), spline(d.get("p", [(0, 0.0)]), fr),
                   spline(d.get("y", [(0, 0.0)]), fr)) for l, d in PES.items()}
    return X

old = bpy.data.actions.get("kb_" + GOLPE)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new("kb_" + GOLPE); acao.use_fake_user = True; G.animation_data.action = None
quadros = []
for fr in range(N):
    X = canais(fr)
    pose(fr, X)                                           # 1ª passada: onde fica o ombro neste quadro
    X["braco"] = {}
    for l, s in SOCO.items():
        sh = P(l + "Arm"); w = spline(s["w"], fr)
        alvo = sh + s["dir"].normalized() * ALC[l] * 1.02     # braço todo esticado, o punho passa do alvo
        polo = sh - U * 0.30 + fora_de(l) * 0.15
        X["braco"][l] = (w, alvo, s["palma"], polo)
    for l, kn in globals().get("GUARDA_SEGUE", {}).items():
        d = spline(kn, fr)
        if d > 0.0005: X["braco"][l] = (1.0, P(l + "Hand") + F * d + fora_de(l) * d * globals().get("GS_FORA", 0.0), None, None)   # (direto: também para fora do rosto)
    pose(fr, X)
    quadros.append({pb.name: pb.matrix_basis.copy() for pb in G.pose.bones})
G.animation_data.action = acao
for fr, q in enumerate(quadros):
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.matrix_basis = q[pb.name]
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("kb_" + GOLPE, N, "quadros | alcance do braço", {l: round(v, 3) for l, v in ALC.items()})
