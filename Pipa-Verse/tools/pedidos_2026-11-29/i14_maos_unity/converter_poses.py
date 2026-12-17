# -*- coding: utf-8 -*-
"""Converte takes de um FBX do esqueleto Genies (exportado pelo Blender) para Resources/pose_*.json, com a MESMA conta do
exportador aprovado (tools/agentes_12-11/t02_manobras_bike1/rodada5_pose/exportar_pose_json_original.py + dedos):
  D = R_pose · R_repouso⁻¹ no espaço do armature; D_unity = M·D·Mᵀ, M = ((-1,0,0),(0,0,1),(0,-1,0)); quadril = M·cabeça do Hips.
Aqui o "espaço do armature" é o do nó 'Genies' do FBX (A⁻¹·global), e o repouso é o Lcl padrão dos nós (rest do Blender).
Uso:
  python converter_poses.py validar   -> converte genies_recolher_pipa.fbx e compara com pose_recolher_pipa.json (prova da conta)
  python converter_poses.py i14       -> converte os 8 takes do item 14 para Resources/pose_i14_<take>.json
"""
import sys, json, os
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_leitor as F

RAIZ = r"D:/Pipa Verse/Pipa-Verse/"
RES = RAIZ + "PipaVerse-Unity63/Assets/PipaVerse/Resources/"
OSSOS = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
         "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
         "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
OSSOS += [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], dtype=float)
TAKES_I14 = ["pinca", "recolher", "puxada", "girar", "pegar_fio", "lancamento", "chegada", "emenda"]


def rot(G):
    R = G[:3, :3].copy()
    for i in range(3): R[:, i] /= np.linalg.norm(R[:, i])
    return R


def quat(R):
    # matriz de rotação -> (x, y, z, w), mesma convenção do mathutils.to_quaternion (w ≥ 0)
    t = np.trace(R)
    if t > 0:
        s = np.sqrt(t + 1.0) * 2; w = 0.25 * s
        x = (R[2, 1] - R[1, 2]) / s; y = (R[0, 2] - R[2, 0]) / s; z = (R[1, 0] - R[0, 1]) / s
    elif R[0, 0] > R[1, 1] and R[0, 0] > R[2, 2]:
        s = np.sqrt(1.0 + R[0, 0] - R[1, 1] - R[2, 2]) * 2; w = (R[2, 1] - R[1, 2]) / s
        x = 0.25 * s; y = (R[0, 1] + R[1, 0]) / s; z = (R[0, 2] + R[2, 0]) / s
    elif R[1, 1] > R[2, 2]:
        s = np.sqrt(1.0 + R[1, 1] - R[0, 0] - R[2, 2]) * 2; w = (R[0, 2] - R[2, 0]) / s
        x = (R[0, 1] + R[1, 0]) / s; y = 0.25 * s; z = (R[1, 2] + R[2, 1]) / s
    else:
        s = np.sqrt(1.0 + R[2, 2] - R[0, 0] - R[1, 1]) * 2; w = (R[1, 0] - R[0, 1]) / s
        x = (R[0, 2] + R[2, 0]) / s; y = (R[1, 2] + R[2, 1]) / s; z = 0.25 * s
    q = np.array([x, y, z, w])
    if q[3] < 0: q = -q
    return q


TWIST = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]


def eixo_rot(e, ang):
    """Rotação de ang (rad) em volta do eixo unitário e (Rodrigues)."""
    e = e / np.linalg.norm(e); K = np.array([[0, -e[2], e[1]], [e[2], 0, -e[0]], [-e[1], e[0], 0]])
    return np.eye(3) + np.sin(ang) * K + (1 - np.cos(ang)) * K @ K


def torcao_mao(Rfa, Rh, Rfa0, Rh0, eixo_local):
    """Giro (rad) da mão em volta do eixo do antebraço, relativo ao repouso (swing-twist, no referencial do antebraço)."""
    q = quat((Rfa.T @ Rh) @ (Rfa0.T @ Rh0).T)
    e = eixo_local / np.linalg.norm(eixo_local)
    t = 2 * np.arctan2(float(q[:3] @ e), float(q[3]))
    return (t + np.pi) % (2 * np.pi) - np.pi


def converter(cena, take, acao, nome_arm="Genies", fps=30, torcao=False):
    sid, a, b = cena.takes()[take]
    passo = F.TICKS / float(fps)
    n = int(round((b - a) / passo)) + 1
    # repouso (rest do Blender) de cada nó no espaço do armature: tirado do par aprovado genies_recolher_pipa.fbx ×
    # pose_recolher_pipa.json (R = Dal⁻¹·Gp, constante nos 19 quadros a 3,6e-6) — o Lcl padrão do FBX é o quadro 0, não o rest
    rot_rest = {}
    for o, R in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "repouso_genies_armature.json"))).items():
        u, _, vt = np.linalg.svd(np.array(R)); rot_rest[o] = u @ vt
    ossos = OSSOS + (TWIST if torcao else [])
    linhas = []; quadril = []
    for i in range(n):
        t = a + i * passo
        g = cena.globais(sid, t)
        A = g[nome_arm]; Ai = np.linalg.inv(A)
        Rp = {o: rot(Ai @ g[o]) for o in OSSOS}
        for o in OSSOS:
            D = Rp[o] @ rot_rest[o].T
            DU = M @ D @ M.T
            linhas.extend(round(float(v), 6) for v in quat(DU))
        if torcao:
            # LEI (CLAUDE.md / feedback-nunca-membro-distorcido): no Genies a pele do antebraço segue só os ForeArmTwist1/2/3Bind;
            # no Blender eles ficaram parados. O giro T da mão × antebraço (em volta do eixo cotovelo→punho, relativo ao repouso)
            # vai ¼, ½, ¾ para os Twist 1/2/3 (cada junta gira T/4; |T| ≤ 98° nas 8 ⇒ ≤ 24,5° por junta, limite 36°)
            for l in ("Left", "Right"):
                pf = (Ai @ g[l + "ForeArm"])[:3, 3]; ph = (Ai @ g[l + "Hand"])[:3, 3]
                eixo_m = ph - pf; eixo_m /= np.linalg.norm(eixo_m)
                T = torcao_mao(Rp[l + "ForeArm"], Rp[l + "Hand"], rot_rest[l + "ForeArm"], rot_rest[l + "Hand"], Rp[l + "ForeArm"].T @ eixo_m)
                Dfa = Rp[l + "ForeArm"] @ rot_rest[l + "ForeArm"].T   # o Twist acompanha o antebraço (filho dele, sem giro próprio)
                for k in (1, 2, 3):
                    D = eixo_rot(eixo_m, T * k / 4.0) @ Dfa
                    linhas.extend(round(float(v), 6) for v in quat(M @ D @ M.T))
        h = M @ (Ai @ g["Hips"][:, 3])[:3]
        quadril.extend(round(float(v), 5) for v in h)
    return dict(acao=acao, fps=fps, quadros=n, ossos=ossos, rot=linhas, quadril=quadril)


def comparar(novo, ref):
    r1 = np.array(novo["rot"]).reshape(-1, 4); r2 = np.array(ref["rot"]).reshape(-1, 4)
    # q e -q são a mesma rotação
    dq = np.minimum(np.abs(r1 - r2).max(1), np.abs(r1 + r2).max(1))
    ang = 2 * np.degrees(np.arccos(np.clip(np.abs((r1 * r2).sum(1)), 0, 1)))
    dh = np.abs(np.array(novo["quadril"]) - np.array(ref["quadril"])).max()
    return dict(quadros=(novo["quadros"], ref["quadros"]), mesmos_ossos=novo["ossos"] == ref["ossos"],
                dif_quat_max=float(dq.max()), angulo_max_graus=float(ang.max()), dif_quadril_max_m=float(dh))


if __name__ == "__main__":
    modo = sys.argv[1] if len(sys.argv) > 1 else "validar"
    aqui = os.path.dirname(os.path.abspath(__file__))
    if modo == "validar":
        # prova independente: o repouso tirado do recolher converte OUTRAS animações aprovadas e bate com os JSON delas
        r = {}
        for fbx, js in (("genies_recolher_pipa", "pose_recolher_pipa"), ("genies_cadeira_sentar", "pose_cadeira_sentar"),
                        ("genies_cadeira_levantar", "pose_cadeira_levantar"), ("genies_cmu_subir_escada", "pose_cmu_subir_escada")):
            c = F.Cena(os.path.join(aqui, "validacao", fbx + ".fbx") if os.path.exists(os.path.join(aqui, "validacao", fbx + ".fbx")) else RAIZ + "PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/" + fbx + ".fbx")
            ref = json.load(open(os.path.join(aqui, "validacao", js + ".json")) if os.path.exists(os.path.join(aqui, "validacao", js + ".json")) else open(RES + js + ".json"))
            tk = list(c.takes())[0]
            try:
                novo = converter(c, tk, js, fps=ref.get("fps", 30))
                if novo["ossos"] != ref["ossos"]:   # referência só com os 22 ossos do corpo (sem dedos): compara esses
                    idx = [novo["ossos"].index(o) for o in ref["ossos"]]; nb = len(novo["ossos"])
                    rr = np.array(novo["rot"]).reshape(novo["quadros"], nb, 4)[:, idx, :]
                    novo = dict(novo, ossos=ref["ossos"], rot=rr.reshape(-1).tolist())
                r[fbx] = comparar(novo, ref)
            except Exception as e:
                r[fbx] = "erro " + repr(e)
            print(fbx, r[fbx])
        json.dump(r, open(os.path.join(aqui, "validacao_conversor.json"), "w"), ensure_ascii=False, indent=1)
    else:
        c = F.Cena(RAIZ + "Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx")
        tks = c.takes()
        print("takes", {k: (round(v[1] / F.TICKS * 30, 2), round(v[2] / F.TICKS * 30, 2)) for k, v in tks.items()},
              "UnitScale", c.gs.get("UnitScaleFactor"))
        destino = sys.argv[2] if len(sys.argv) > 2 else os.path.join(aqui, "poses")
        os.makedirs(destino, exist_ok=True)
        for tk in TAKES_I14:
            d = converter(c, tk, "i14_" + tk + "_APROVADA", fps=24, torcao=True)   # cena do Blender a 24 q/s (chaves de 1/24 s no FBX)
            caminho = os.path.join(destino, "pose_i14_" + tk + ".json")
            json.dump(d, open(caminho, "w"))
            print("POSE", caminho, d["quadros"], "quadril0", d["quadril"][:3])
