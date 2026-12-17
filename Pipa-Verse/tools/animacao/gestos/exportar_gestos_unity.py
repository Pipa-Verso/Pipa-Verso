# Exporta os 6 GESTOS APROVADOS (08–09/10/2026) para o Unity no formato de exportar_kb_unity.py (rotação de cada osso em relação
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
ACOES = {"pose_gesto_acenar": "gesto_acenar_APROVADA", "pose_gesto_gesticular": "gesto_gesticular_APROVADA",
         "pose_gesto_celular": "gesto_celular_APROVADA", "pose_gesto_beber": "gesto_beber_APROVADA",
         "pose_gesto_apontar": "gesto_apontar_APROVADA", "pose_gesto_cruzar": "gesto_cruzar_APROVADA"}
for arq, acao in ACOES.items():
    a = bpy.data.actions[acao]; G.animation_data.action = a; N = int(a.frame_range[1]) + 1
    if acao in ("gesto_gesticular_APROVADA", "gesto_celular_APROVADA", "gesto_beber_APROVADA", "gesto_apontar_APROVADA", "gesto_cruzar_APROVADA", "gesto_acenar_APROVADA"):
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


def ref_mao():
    W = pb['RightHand'].head; e = (pb['RightHandMiddle1'].head - W); Lm = e.length; e = e.normalized()
    lg = pb['RightHandIndex1'].head - pb['RightHandPinky1'].head; lg = (lg - e * lg.dot(e)).normalized()
    pa = (-e.cross(lg)).normalized()
    return W, e, lg, pa, Lm


def comp(v, e, lg, pa): return [round(v.dot(e), 5), round(v.dot(lg), 5), round(v.dot(pa), 5)]


Ainv = G.matrix_world.inverted()
for nome, acao_g, acao_o, eixo_long, eixo_frente, comp_m in (("celular", "gesto_celular_APROVADA", "celular_objeto_APROVADA", 1, 2, None),
                                                            ("lata", "gesto_beber_APROVADA", "lata_objeto_APROVADA", 2, 0, None)):
    ob = bpy.data.objects["Celular" if nome == "celular" else "Lata"]
    G.animation_data.action = bpy.data.actions[acao_g]; ob.animation_data.action = bpy.data.actions[acao_o]
    sc.frame_set(0); bpy.context.view_layer.update()
    W, e, lg, pa, Lm = ref_mao()
    Mo = Ainv @ ob.matrix_world; R = Mo.to_3x3(); s = R.col[0].length; R = R.normalized()
    centro = Mo.translation
    comprimento = (0.15 if nome == "celular" else 0.122) * (s / (0.075 if nome == "celular" else 0.122 / 4.021)) * (1.0 if nome == "celular" else 1.0)
    comprimento = s * (2.0 if nome == "celular" else 4.021)          # tamanho real do objeto aqui (unidades do modelo × escala)
    d = dict(objeto=nome, centro=comp(centro - W, e, lg, pa), comprido=comp(R.col[eixo_long], e, lg, pa), frente=comp(R.col[eixo_frente], e, lg, pa),
             comprimento_maos=round(comprimento / Lm, 5), mao_m=round(Lm, 5),
             nota="em unidades do referencial anatômico da mão direita: x = punho→base do médio (comprimento da mão = 1), y = mindinho→indicador, z = palma (para fora da palma). 'comprido' = eixo longo do objeto (celular: Y do modelo; lata: Z, base→abertura); 'frente' = celular: tela (Z do modelo); lata: X do modelo")
    d['centro'] = [round(c / Lm, 5) for c in d['centro']]
    json.dump(d, open(os.path.join(SAIDA, f"objeto_{nome}.json"), "w"), indent=1)
    print(nome, d)
