# Nadar submerso (06/10/2026) — natação, etapa 5. Ciclo contínuo de 1,2 s (36 quadros) da MESMA braçada de peito + pernada
# de rã aprovadas no mergulho_cabeca_APROVADA e no afundar_APROVADA (chaves MAO_K/POLO_K/PALMA_K/PERNA_K/PF_K da fonte do
# afundar). Corpo deitado ~0,65 m abaixo da linha d'água do nado (onde o afundar termina), no lugar (o Unity anda a cápsula).
# Corpo sobe a cabeça 2° na puxada e desce na pernada; quadril oscila 1,5 cm. Começa e termina em flecha (= fim do afundar).
# Grava SÓ a ação "nadar_submerso" (nova).
import bpy, math
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\mergulho\afundar_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---------------------------------------------------------------- grava")]
g = {"__name__": "__fonte__"}; exec(compile(src, FONTE, "exec"), g)
G, P, Wm, U, O = g["G"], g["P"], g["Wm"], g["U"], g["O"]
from mathutils import Vector
NOME = "nadar_submerso"; FPS = 30; CIC = 1.2; N = int(CIC * FPS)
PROF = 0.65
g["T_BL"] = -1.0; g["T_RETA"] = -1.0                              # sem mistura com o nado; pernas na linha do corpo
g["PHI"] = [(0.0, 89.0), (0.30, 87.0), (0.60, 88.0), (0.95, 90.0), (1.2, 89.0)]
g["CAB"] = [(0.0, -4.0), (1.2, -4.0)]
g["ARCO"] = [(0.0, 2.0), (0.4, 4.0), (0.9, 1.0), (1.2, 2.0)]
g["fase"] = lambda t: (t % CIC) / CIC
sc = bpy.context.scene; MESH = bpy.data.objects["Default"]
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]
TZS = []; ROT = []; ACIMA = 9.0
for fr in range(N + 1):                                          # quadro N = quadro 0 (só para medir o laço; não é gravado)
    t = fr / FPS
    hip = Vector((O.x, O.y, g["AGUA"] - PROF + 0.015 * math.sin(2 * math.pi * t / CIC - 0.8)))
    info, A = g["pose"](fr, hip)
    ROT.append({b: Wm(b).to_quaternion() for b in OSSOS})
    if fr == N: break
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    TZS += [info["Left"], info["Right"]]
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    ACIMA = min(ACIMA, g["AGUA"] - max((MESH.matrix_world @ v.co).z for v in me.vertices)); MESH.evaluated_get(dg).to_mesh_clear()
pico = []
for b in OSSOS:
    w = []
    for i in range(N):
        d = ROT[i + 1][b] @ ROT[i][b].inverted(); ax, an = d.to_axis_angle(); an = an if an <= math.pi else an - 2 * math.pi
        w.append(ax * math.degrees(an))
    ac = [((w[(i + 1) % N] - w[i]).length, (i + 1) % N) for i in range(N)]       # inclui a emenda do laço
    pico.append((round(max(ac)[0], 1), max(ac)[1], b))
pico.sort(reverse=True)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros (laço de %.1f s); quadril %.2f m abaixo d'água; ponto mais alto da malha %.2f m abaixo d'água" % (CIC, PROF, ACIMA))
print("tornozelo real (+ = ponta para baixo) min %.1f max %.1f (LEI -20..+35)" % (min(TZS), max(TZS)))
print("tremor (com a emenda do laço):", pico[:6])
