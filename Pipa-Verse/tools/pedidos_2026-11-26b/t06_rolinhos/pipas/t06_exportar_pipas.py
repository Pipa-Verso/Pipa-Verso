# 27/11: exporta UMA pipa por chamada (MCP, lei de 27/11) as poses APROVADAS de segurar pipa, no formato de
# tools/loja/poses/unity/exportar_loja_unity.py (rotação de cada osso em relação ao repouso, eixos do Unity, + quadril), lendo as ações
# segurar_pipa_<nome> e segurar_pipa_<nome>_pipa sem alterá-las. Saída: pose_segurar_pipa_<id>.json + segurar_pipa_<id>_na_mao.json.
# O quadro da pipa (o, eixo y, eixo z, por quadro, referencial do avatar) é o da RAIZ "Corpo" do Unity (Pipa.ConstruirMalha):
#   Corpo (escala = "escala" do json) → Modelo (posição local "off", escala s do modelo) → malha no referencial do objeto do Blender.
# No Blender a pipa está no empty PEGA_<nome> (escala S = s × escala); ponto do objeto p → mundo = E·(S·(p + t)), t = origem do
# objeto no empty. Então a raiz no Unity fica em o' = o + Ru·(S·M·t − escala·off), com Ru = M·R_E·Mᵀ.
import bpy, json, os
from mathutils import Matrix, Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t06_rolinhos\pipas\unity"
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))          # Blender -> Unity (o mesmo do exportador da loja)
BASE = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
TORCAO = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
CAT = {p["modelo"]: p for p in json.load(open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\PipasModelos\catalogo.json", encoding="utf-8"))["pipas"]}

def id_unity(nome): return "quadrada" if nome == "PipaA_quadrada" else nome

def exportar(nome, quadros=60):
    os.makedirs(SAIDA, exist_ok=True)
    sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
    e = bpy.data.objects["PEGA_" + nome]; c = bpy.data.collections[nome]
    acao = bpy.data.actions["segurar_pipa_" + nome]; acao_p = bpy.data.actions["segurar_pipa_" + nome + "_pipa"]
    # estado de antes (a linha do tempo NLA aprovada) — volta igual no fim; nada é salvo
    antes = (G.animation_data.use_nla, G.animation_data.action, e.animation_data.use_nla, e.animation_data.action, sc.frame_current)
    G.animation_data.use_nla = False; G.animation_data.action = acao
    e.animation_data.use_nla = False; e.animation_data.action = acao_p
    try:
        OSSOS = [n for n in BASE + DEDOS + TORCAO if n in pb]
        F0 = int(round(acao.frame_range[0]))
        Ginv = G.matrix_world.inverted()
        # origem do objeto do modelo (a vela/o papel) no referencial do empty (sem escala)
        ref = next(o for o in c.all_objects if o.type == 'MESH' and (o.name.endswith("_vela") or o.name.endswith("_papel")))
        sc.frame_set(int(round(acao.frame_range[0]))); bpy.context.view_layer.update()
        Rel = e.matrix_world.inverted() @ ref.matrix_world          # objeto do modelo no referencial do empty (sem a escala S)
        t = Rel.translation.copy()
        desvio_giro = max(abs(Rel.to_3x3()[i][j] - (1 if i == j else 0)) for i in range(3) for j in range(3))
        if nome in CAT:
            i = CAT[nome]; s_mod = min(1 / 0.608, 1.6 / max(i["largura"], i["altura"])); off = Vector((0, -0.45, 0))
        else:
            s_mod = 1 / 0.608; off = Vector((0, -0.45 - 0.006 * s_mod, 0))
        rot, quadril, q9 = [], [], []; S = None
        for k in range(quadros):
            sc.frame_set(F0 + k); bpy.context.view_layer.update()
            for n in OSSOS:
                D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
                q = (M @ D @ M.transposed()).to_quaternion()
                rot += [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]
            h = M @ pb["Hips"].head; quadril += [round(h.x, 5), round(h.y, 5), round(h.z, 5)]
            A = Ginv @ e.matrix_world
            S = A.to_3x3().col[0].length
            R = A.to_3x3().normalized(); Ru = M @ R @ M.transposed(); o = M @ A.translation
            esc = S / s_mod
            o2 = o + Ru @ ((M @ t) * S - off * esc)
            q9 += [round(v, 6) for v in (o2.x, o2.y, o2.z, Ru.col[1].x, Ru.col[1].y, Ru.col[1].z, Ru.col[2].x, Ru.col[2].y, Ru.col[2].z)]
        idu = id_unity(nome)
        json.dump(dict(acao="segurar_pipa_" + nome + "_APROVADA_27-11", fps=30, quadros=quadros, ossos=OSSOS, rot=rot, quadril=quadril),
                  open(os.path.join(SAIDA, "pose_segurar_pipa_" + idu + ".json"), "w"))
        json.dump(dict(quadros=quadros, escala=round(S / s_mod, 6), q=q9,
                       t06="27/11/2026: pose APROVADA pelo Eduardo; quadro = raiz Corpo da pipa (Pipa.ConstruirMalha), escala = da raiz"),
                  open(os.path.join(SAIDA, "segurar_pipa_" + idu + "_na_mao.json"), "w"))
        return {"id": idu, "ossos": len(OSSOS), "quadros": quadros, "escala_raiz": round(S / s_mod, 4), "S": round(S, 4),
                "t_objeto_no_empty": [round(x, 4) for x in t], "desvio_giro_objeto": round(desvio_giro, 5)}
    finally:
        G.animation_data.action = antes[1]; G.animation_data.use_nla = antes[0]
        e.animation_data.action = antes[3]; e.animation_data.use_nla = antes[2]
        sc.frame_set(antes[4])
