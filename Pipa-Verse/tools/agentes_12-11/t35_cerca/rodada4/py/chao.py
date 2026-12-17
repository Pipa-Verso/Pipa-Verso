# t35 rodada 4 — chão REAL sob a base, lido do disco (sem Unity): malhas que o Unity reportou como chão sob a base
# (base4_simular.txt 13/11 08:33): LN_R1_Q-2_5 (rua/calçada do R1, colisor _COL e render _LOD0 com material por submalha),
# Patamar_Alto e Escada_Laje (Bairro_LajeNova). Raio vertical em numpy.
import sys, numpy as np
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t20_sombra_chao/py")
import malhas
R = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/"
OFF = np.array([-10.0, 0.25, 323.0])
MAT_Q = ["Rua_Asfalto_LajeNova", "Meio_fio.002", "Rua_Calcada_LajeNova", "R1_Concreto_aparente", "Faixa_amarela"]  # LOD0, ordem do MeshRenderer
CAIXA = (-112, 364, -47, 398)
class Malha:
    def __init__(s, nome, arq, off, mats=None, fid=None):
        d = malhas.ler(arq); (n, pos, tris) = d[fid] if fid else list(d.values())[0]
        P = np.array(pos) + off; tri = []; sub = []
        for k, ts in enumerate(tris): tri += ts; sub += [k] * len(ts)
        tri = np.array(tri); sub = np.array(sub); V = P[tri]
        mn = V.min(1); mx = V.max(1)
        ok = (mx[:, 0] > CAIXA[0]) & (mn[:, 0] < CAIXA[2]) & (mx[:, 2] > CAIXA[1]) & (mn[:, 2] < CAIXA[3])
        s.nome = nome; s.V = V[ok]; s.sub = sub[ok]; s.mn = mn[ok]; s.mx = mx[ok]; s.mats = mats
    def hits(s, x, z):
        """todas as alturas y onde a vertical (x,z) corta a malha, com a submalha"""
        m = (s.mn[:, 0] <= x) & (s.mx[:, 0] >= x) & (s.mn[:, 2] <= z) & (s.mx[:, 2] >= z)
        if not m.any(): return []
        V = s.V[m]; a, b, c = V[:, 0], V[:, 1], V[:, 2]
        d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2])
        nz = np.abs(d) > 1e-12; d = np.where(nz, d, 1)
        l1 = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / d
        l2 = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / d
        l3 = 1 - l1 - l2; e = -1e-6
        dentro = nz & (l1 >= e) & (l2 >= e) & (l3 >= e)
        y = l1 * a[:, 1] + l2 * b[:, 1] + l3 * c[:, 1]
        sb = s.sub[m]
        return [(float(y[i]), (s.mats[sb[i]] if s.mats else str(sb[i]))) for i in np.where(dentro)[0]]
Q = R + "MalhaViaria/LN_R1/LN_R1_"
def cena():
    """COLISORES que o Unity enxerga como chão perto da laje (mesma malha do MeshCollider de cada objeto na cena; transform conferido
    na cena: tiles LN_R1_Q* identidade; Patamar_Alto/Escada_Laje filhos de Bairro_LajeNova (−10; 0,25; 323), Escada +2,53 em z).
    Material dos tiles = submalha do _COL (= índice do material no LOD0: 0 asfalto, 1 meio-fio, 2 calçada, 3 concreto, conferido)."""
    M = [Malha("LN_R1_" + q, Q + q + "_COL.asset", np.zeros(3), MAT_Q) for q in ("Q-2_5", "Q-1_5", "Q-2_6")]
    M.append(Malha("Patamar_Alto", R + "../Colisao_T14/FaceDupla/colisao_face_dupla_local_fachada 2.asset", OFF, ["LN_piso"], fid="5644349490440944864"))
    M.append(Malha("Escada_Laje", R + "Recortes/Escada_Laje_t15.asset", OFF + np.array([0, 0, 2.5299988]), ["LN_degrau", "lado"]))
    return M
def chao(M, x, z, ytopo=15.2):
    """primeiro chão abaixo de ytopo (como o RaycastAll do t35_base4_sim): (y, objeto, material)"""
    best = None
    for m in M:
        for y, mat in m.hits(x, z):
            if y <= ytopo and (best is None or y > best[0]): best = (y, m.nome, mat)
    return best
