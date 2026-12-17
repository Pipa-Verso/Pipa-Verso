# P11 (25/11/2026) — POSE: mede o moletom ORIGINAL (sem mexer na peça), com a régua exata (p11_menino), FORA do Unity e do Blender:
#  (a) nos clipes gravados na vaga P11_QUADROS2 (medidas/p11_ossos_unity.txt: ossos de todos os quadros de andar, idle, idle_peso,
#      sentado, pipa_parado, puxar_linha, do corpo de menino com o moletom) — antes prova que a conta fecha com as malhas assadas;
#  (b) nos 8 quadros gravados pelo P07, abrindo o braço esquerdo como a correção do P04_PELE_BRACO: rotação só no ombro (osso do
#      braço e tudo abaixo dele), em volta do eixo frente–trás do PEITO, passando pela junta do ombro; +0, +4, +9, +14, +20, +26, +32°.
# Medidas por quadro: manga × tronco da peça (régua do P07: voltas, sem a costura + 1 aresta) e roupa × pele na axila/manga.
# Uso: python p11_pose.py clipes | abrir | tudo
import sys, os, re, numpy as np
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import p11_medir as pm, p11_menino as mn, p11_asset
tr = pm.tr; pele = tr.pele
NOMES = ["LeftUpLegTwist2Bind", "HipsBind", "RightUpLegTwist2Bind", "SpineBind", "Spine1Bind", "Spine2Bind", "RightShoulderBind", "LeftShoulderBind",
         "LeftArmTwist1Bind", "LeftArmTwist3Bind", "LeftArmTwist2Bind", "NeckBind", "RightArmTwist1Bind", "RightArmTwist2Bind", "RightArmTwist3Bind",
         "RightForeArmTwist2Bind", "RightForeArmTwist3Bind", "RightForeArmTwist1Bind", "RightHandBind", "RightHandThumb1Bind", "LeftForeArmTwist2Bind",
         "LeftForeArmTwist3Bind", "LeftForeArmTwist1Bind", "LeftHandBind", "LeftHandThumb1Bind"]       # ordem dos ossos da peça (PecaAvatar)
ARQ = os.path.join(AQ, "medidas", "p11_ossos_unity.txt")
a = p11_asset.ler_asset(pm.ASSET); m0 = pm.MalhaArr("original", a["pos"], a["W"], a["I"], a["tri"], a["bp"])
G = mn.Corpo(m0.R, m0.D, m0.po); S = mn.Corpo(pele.R, pele.D, pele.po)
zona = (np.abs(m0.R[:, 0]) > 0.11) & (np.abs(m0.R[:, 0]) < 0.34) & (m0.R[:, 1] > 0.84)
# os 16 vértices do original fora da axila que o coordenador mandou listar à parte (ombro direito erguido, punho, cotovelo)
FORA = np.zeros(m0.nv, bool); FORA[[1399, 1406, 1407, 1408, 1410, 1418, 1419, 1420, 1421, 1423, 1781, 1787, 1790, 1884, 1885, 1888]] = True
axila = zona & ~FORA & ~((np.abs(m0.R[:, 0]) > 0.275)) & ~((np.abs(m0.R[:, 0]) < 0.20) & (m0.R[:, 1] > 1.085))   # sem cotovelo e sem a capa do ombro


def ler_ossos():
    nomes_pele = None; clipes = {}; ordem = []; cur = None; bake = {}; nome_bake = None
    for l in open(ARQ, encoding="utf-8"):
        t = l.split()
        if not t: continue
        if t[0] == "MALHA" and "_6_" in t[1] and "AvatarBase" in t[1]: nomes_pele = t[4:]
        elif t[0] == "Q": cur = (t[1], int(t[2])); clipes[cur] = {}; ordem.append(cur); nome_bake = None
        elif t[0] == "B": clipes[cur][t[1]] = np.array(t[2:14], float).reshape(3, 4)
        elif t[0] == "P": nome_bake = (cur, t[1]); bake[nome_bake] = []
        elif t[0] == "V" and nome_bake: bake[nome_bake].append([float(x) for x in t[1:4]])
    return nomes_pele, clipes, ordem, {k: np.array(v) for k, v in bake.items()}


def para_A(M, nomes, bp, d):
    """Matrizes do Unity (osso -> espaço do Animator) -> transformações do meu modelo, por osso da malha (ordem das bindposes)."""
    A = np.zeros((len(nomes) * 4, 3))
    for b, n in enumerate(nomes):
        K = np.vstack([M[n], [0, 0, 0, 1]]) @ bp[b]; K3 = K[:3, :3]; t = K[:3, 3]
        A[b * 4:b * 4 + 3] = K3.T; A[b * 4 + 3] = t - K3 @ d[b]
    return A


def medir_quadro(Ag, As):
    Q = G.posar(Ag); Sp = S.posar(As)
    d, p = pm.dentro_solda(m0, Q)
    iz = np.where(zona)[0]; w = np.abs(tr.voltas(Sp, pele.tri, Q[iz])) > 0.5; den = iz[w]
    prof = float(cKDTree(Sp).query(Q[den])[0].max()) if len(den) else 0.0
    return len(d), p, int(axila[den].sum()), int(FORA[den].sum()), int((~axila[den] & ~FORA[den]).sum()), prof, d, den


def clipes():
    nomes_pele, cl, ordem, bake = ler_ossos(); assert len(nomes_pele) == pele.nb, (len(nomes_pele), pele.nb)
    print("## prova: malhas assadas no Unity × minha conta (mesmos ossos), no quadro do meio de cada clipe")
    for (cur, nome), V in bake.items():
        if "rec7sgn6" in nome and len(V) == m0.nv: e = np.linalg.norm(G.posar(para_A(cl[cur], NOMES, m0.bp, G.d)) - V, axis=1); rot = "moletom"
        elif "_6_" in nome and len(V) == pele.nv: e = np.linalg.norm(S.posar(para_A(cl[cur], nomes_pele, pele.bp, S.d)) - V, axis=1); rot = "pele"
        else: continue
        print(f"  {cur[0]} quadro {cur[1]} {rot}: erro mediano {np.median(e)*1000:.3f} mm, máx {e.max()*1000:.3f} mm")
    print("\n## moletom ORIGINAL nos clipes (todos os quadros)")
    print("| clipe | quadros | manga × tronco: quadros com vértice dentro | pior (v, mm) | roupa × pele NA AXILA: quadros | pior (v, ~mm) | fora da axila (lista à parte / outros) |")
    print("|---|---|---|---|---|---|---|")
    res = {}
    for nome in dict.fromkeys(c for c, _ in ordem):
        qs = [k for k in ordem if k[0] == nome]; r = []
        for k in qs:
            r.append(medir_quadro(para_A(cl[k], NOMES, m0.bp, G.d), para_A(cl[k], nomes_pele, pele.bp, S.d)))
        res[nome] = r
        nm = sum(1 for x in r if x[0]); pm_ = max(r, key=lambda x: (x[0], x[1])); na = sum(1 for x in r if x[2]); pa = max(r, key=lambda x: (x[2], x[5]))
        vm = sorted(set(int(v) for x in r for v in x[6])); va = sorted(set(int(v) for x in r for v in x[7] if axila[v]))
        print(f"| {nome} | {len(qs)} | {nm} | {pm_[0]} v, {pm_[1]*1000:.1f} mm | {na} | {pa[2]} v, ~{pa[5]*1000:.0f} mm | {max(x[3] for x in r)} / {max(x[4] for x in r)} |", flush=True)
        print(f"|  | vértices da manga: {vm[:14]} | vértices na pele (axila): {va[:16]} |")
    return res


def abrir(A, graus, nomes, po_d, esquerda):
    """Roda os ossos do braço esquerdo (ArmTwist1 para baixo) 'graus' em volta do eixo frente do peito pela junta do ombro."""
    if graus == 0: return A
    A = A.reshape(len(nomes), 4, 3).copy(); i_sp = nomes.index("Spine2Bind"); i_om = nomes.index("LeftArmTwist1Bind")
    u = np.array([0, 0, 1.0]) @ A[i_sp][:3]; u /= np.linalg.norm(u)
    c = np.append(po_d[i_om], 1.0) @ A[i_om]
    lado = np.array([-1.0, 0, 0]) @ A[i_sp][:3]; lado /= np.linalg.norm(lado)                     # esquerda do corpo (x negativo no Unity)
    i_cot = nomes.index("LeftForeArmTwist1Bind"); cot = np.append(po_d[i_cot], 1.0) @ A[i_cot]
    def rot(th):
        K = np.array([[0, -u[2], u[1]], [u[2], 0, -u[0]], [-u[1], u[0], 0]]); return np.eye(3) + np.sin(th) * K + (1 - np.cos(th)) * (K @ K)
    th = np.radians(graus); Rm = rot(th)
    if ((cot - c) @ Rm.T - (cot - c)) @ lado < 0: Rm = rot(-th)                                   # o sentido que AFASTA o cotovelo do tronco
    for b in esquerda:
        A[b][:3] = A[b][:3] @ Rm.T; A[b][3] = (A[b][3] - c) @ Rm.T + c
    return A.reshape(len(nomes) * 4, 3)


def abrir_tabela(graus=(0, 4, 9, 14, 20, 26, 32)):
    nomes_pele = ler_ossos()[0]
    esq_g = [i for i, n in enumerate(NOMES) if n.startswith("Left") and ("Arm" in n or "Hand" in n)]
    esq_s = [i for i, n in enumerate(nomes_pele) if n.startswith("Left") and ("Arm" in n or "Hand" in n)]
    pg = m0.po + G.d; ps = pele.po + S.d
    print("\n## moletom ORIGINAL nos 8 quadros do P07, abrindo o braço esquerdo no ombro (eixo frente do peito)")
    print("cada célula: manga × tronco (v, mm) / roupa × pele na axila (v)   [fora da axila, lista à parte, não muda com o braço esquerdo]")
    print("| quadro | estado | " + " | ".join(f"+{g}°" for g in graus) + " | abre até zerar manga×tronco | até zerar a pele na axila |")
    print("|---|---|" + "---|" * (len(graus) + 2))
    for rot, est, A, Ap in pm.quadros()[1:]:
        cel = []; zm = None; zp = None
        for g in graus:
            r = medir_quadro(abrir(A, g, NOMES, pg, esq_g), abrir(Ap, g, nomes_pele, ps, esq_s))
            cel.append(f"{r[0]} v {r[1]*1000:.1f} / {r[2]} v")
            if zm is None and r[0] == 0: zm = g
            if zp is None and r[2] == 0: zp = g
        print(f"| {rot} | {est[:22]} | " + " | ".join(cel) + f" | {'+%d°' % zm if zm is not None else 'não zera até +%d°' % graus[-1]} | {'+%d°' % zp if zp is not None else 'não zera até +%d°' % graus[-1]} |", flush=True)


if __name__ == "__main__":
    modo = sys.argv[1] if len(sys.argv) > 1 else "tudo"
    if modo in ("clipes", "tudo"): clipes()
    if modo in ("abrir", "tudo"): abrir_tabela()
