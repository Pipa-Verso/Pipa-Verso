# Exportador de pose para o Unity (15/10/2026) — reescrito no MESMO formato do Animacoes/CMU/exportar_pose_json.py (que sumiu do
# disco), lido por Assets/PipaVerse/Scripts/PoseCalculadaGenies.cs:
#   {"acao", "fps", "quadros", "ossos": [22 do corpo + 30 dos dedos], "rot": [x,y,z,w por osso por quadro],
#    "quadril": [x,y,z por quadro]}
# rot = rotação de cada osso RELATIVA AO REPOUSO no espaço do armature (D = pose · repouso⁻¹), no eixo do Unity;
# o leitor faz osso.rotation = R · D · repouso. quadril = cabeça do Hips no espaço do armature, no eixo do Unity.
# Eixos: Blender (Z cima, frente −Y, +X = esquerda) → Unity (Y cima, frente +Z, +X = direita): vetor (x, y, z) → (−x, z, −y);
# quatérnion (w, x, y, z) → (w, x, −z, y) [a parte própria da reflexão; sinal de w normalizado ≥ 0].
# Uso: exec(...); exportar(nome_da_acao, objeto_armature, caminho_saida) → dict
import bpy, json
OSSOS = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
         "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
         "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
OSSOS += [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
OSSOS += [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]   # 16/10: torção do antebraço (a pele do antebraço segue só eles)
OSSOS += [f"{l}{p}Twist{k}Bind" for l in ("Left", "Right") for p in ("UpLeg", "Leg") for k in (1, 2, 3)]   # 18/10: torção da coxa/canela (a pele da perna segue só eles)


def _q_unity(q):
    w, x, y, z = q.w, q.x, -q.z, q.y
    if w < 0: w, x, y, z = -w, -x, -y, -z
    return [round(x, 6), round(y, 6), round(z, 6), round(w, 6)]


def exportar(acao, arm, saida, fps=30):
    sc = bpy.context.scene; act = bpy.data.actions[acao]
    if arm.animation_data is None: arm.animation_data_create()
    antes = (arm.animation_data.action, arm.animation_data.action_slot)
    arm.animation_data.action = act
    if arm.animation_data.action_slot is None and len(act.slots): arm.animation_data.action_slot = act.slots[0]
    f0, f1 = map(int, act.frame_range); P = arm.pose.bones; B = arm.data.bones
    rest = {n: B[n].matrix_local.to_3x3().inverted() for n in OSSOS}
    rot, quadril = [], []
    for f in range(f0, f1 + 1):
        sc.frame_set(f); bpy.context.view_layer.update()
        for n in OSSOS: rot += _q_unity((P[n].matrix.to_3x3() @ rest[n]).to_quaternion())
        h = P["Hips"].head; quadril += [round(-h.x, 5), round(h.z, 5), round(-h.y, 5)]
    d = {"acao": act.name, "fps": fps, "quadros": f1 - f0 + 1, "ossos": OSSOS, "rot": rot, "quadril": quadril}
    with open(saida, "w", encoding="utf-8") as fh: json.dump(d, fh, ensure_ascii=False, separators=(",", ":"))
    arm.animation_data.action, slot = antes
    if antes[0] is not None and slot is not None: arm.animation_data.action_slot = slot
    return d
