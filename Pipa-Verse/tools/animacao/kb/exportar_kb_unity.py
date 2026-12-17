# Exporta os golpes APROVADOS (07/10/2026) para o Unity no formato de exportar_pose_json.py (rotação de cada osso em
# relação ao repouso, eixos do Unity, + quadril no referencial do armature). Inclui dedos e os ossos de torção do
# antebraço (…ForeArmTwist1-3Bind), que agora são animados (senão o cotovelo/pulso torcem). Saída: export_unity/kb/.
import bpy, json, os
from mathutils import Matrix
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\export_unity\kb"; os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
G.animation_data.use_nla = False
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
BASE = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
TORCAO = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
OSSOS = [n for n in BASE + DEDOS + TORCAO if n in pb]
ACOES = {"pose_kb_guarda": "kb_guarda_APROVADA", "pose_kb_jab": "kb_jabg", "pose_kb_direto": "kb_direto_APROVADA", "pose_kb_gancho": "kb_gancho_APROVADA",
         "pose_kb_uppercut": "kb_uppercut_APROVADA", "pose_kb_circular": "kb_circular_APROVADA", "pose_kb_teep": "kb_teep_APROVADA",
         "pose_kb_joelhada": "kb_joelhada_APROVADA"}
for arq, acao in ACOES.items():
    a = bpy.data.actions[acao]; G.animation_data.action = a; N = int(a.frame_range[1]) + 1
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
