# Exporta uma ação do esqueleto Genies como poses por quadro, para aplicar DIRETO nos ossos do Genies no Unity
# (sem retarget Humanoid). Para cada osso: rotação no espaço do armature relativa ao repouso (Δ = Rpose · Rrepouso⁻¹),
# convertida para o espaço do Unity (Genies: frente +Z, cima +Y, direita +X); quadril: posição no referencial do ciclo.
# Uso: blender -b blend -P exportar_pose_json.py -- saida.json ACAO [BALANCO_BRACOS_GRAUS]
import bpy, sys, json, math
from mathutils import Matrix
args = sys.argv[sys.argv.index("--") + 1:]
SAIDA, ACAO = args[0], args[1]
BALANCO_BRACOS = math.radians(float(args[2])) if len(args) > 2 else 0.0
arm = bpy.data.objects["Genies"]; arm.animation_data.action = bpy.data.actions[ACAO]
pb = arm.pose.bones; bones = arm.data.bones; sc = bpy.context.scene
OSSOS = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
         "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
         "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
# Blender (esquerda do boneco +X, frente -Y, cima +Z) -> Unity (direita +X, frente +Z, cima +Y)
# linhas: x_U = -x_B ; y_U = z_B ; z_U = -y_B
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
f0, f1 = map(int, bpy.data.actions[ACAO].frame_range)
rot = []; quadril = []
for f in range(f0, f1 + 1):
    sc.frame_set(f)
    fase = (f - f0) / max(1, f1 - f0) * (4 * math.pi)
    linha = []
    for n in OSSOS:
        D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
        if BALANCO_BRACOS and n in ("LeftArm", "RightArm", "LeftForeArm", "RightForeArm"):
            lado = 1 if n.startswith("Left") else -1
            amplitude = BALANCO_BRACOS if n.endswith("Arm") and not n.endswith("ForeArm") else BALANCO_BRACOS * 0.4
            angulo = amplitude * lado * math.sin(fase)
            if n.endswith("ForeArm"):
                angulo += BALANCO_BRACOS * 0.45
            D = Matrix.Rotation(angulo, 3, "X") @ D
        DU = M @ D @ M.transposed()
        q = DU.to_quaternion()
        # Unity é mão esquerda: a conjugação por M (det -1) já leva à rotação correta; Quaternion do Unity = (x, y, z, w)
        linha.append([round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)])
    rot.append(linha)
    h = M @ pb["Hips"].head
    quadril.append([round(h.x, 5), round(h.y, 5), round(h.z, 5)])
json.dump(dict(acao=ACAO, fps=30, quadros=f1 - f0 + 1, ossos=OSSOS,
               rot=[v for linha in rot for q in linha for v in q], quadril=[v for h in quadril for v in h]), open(SAIDA, "w"))
print("POSE", SAIDA, f1 - f0 + 1)
