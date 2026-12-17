# Exporta SÓ o gesto_guardar_celular_APROVADA (09/10/2026); mesmo formato dos 6 GESTOS APROVADOS (08–09/10/2026) para o Unity no formato de exportar_kb_unity.py (rotação de cada osso em relação
# ao repouso, eixos do Unity, + quadril), lido pelo PoseCalculadaGenies. Inclui dedos e torção do antebraço.
# Objetos (celular, lata): encaixe no REFERENCIAL ANATÔMICO da mão direita (punho→médio, mindinho→indicador, palma), em unidades
# de "comprimento da mão" — o Unity refaz o mesmo referencial pelos ossos de cada NPC (como a vassoura do gari).
import bpy, json, os
from mathutils import Matrix, Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\export_unity\gestos"; os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
G.animation_data.use_nla = False
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
BASE = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
TORCAO = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
OSSOS = [n for n in BASE + DEDOS + TORCAO if n in pb]
ACOES = {"pose_gesto_guardar_celular": "gesto_guardar_celular_APROVADA"}
for arq, acao in ACOES.items():
    a = bpy.data.actions[acao]; G.animation_data.action = a; N = int(a.frame_range[1]) + 1
    if False and acao in ("gesto_gesticular_APROVADA", "gesto_celular_APROVADA", "gesto_beber_APROVADA", "gesto_apontar_APROVADA", "gesto_cruzar_APROVADA", "gesto_acenar_APROVADA"):
        N = int(a.frame_range[1])          # o último quadro repete o primeiro (laço): não exporta duplicado
        if acao == "gesto_acenar_APROVADA": N = int(a.frame_range[1]) + 1
    rot, quadril = [], []
    for k in range(N):
        sc.frame_set(k)
        for n in OSSOS:
            D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
            q = (M @ D @ M.transposed()).to_quaternion()
            rot += [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]
        h = M @ pb["Hips"].head; quadril += [round(h.x, 5), round(h.y, 5), round(h.z, 5)]
    json.dump(dict(acao=acao, fps=30, quadros=N, ossos=OSSOS, rot=rot, quadril=quadril), open(os.path.join(SAIDA, arq + ".json"), "w"))
    print(arq, N, "quadros", len(OSSOS), "ossos")

