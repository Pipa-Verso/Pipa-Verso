# P11 (25/11/2026) — complemento da POSE, fora do Unity e do Blender, régua exata (p11_menino):
#   variante <rotulo> <previa.npz> <clipe>   mede uma variante da peça (mesma topologia do original) em TODOS os quadros de um clipe
#                                             gravado (p11_ossos_unity.txt): manga × tronco, roupa × pele na axila, área dos triângulos
#                                             mexidos contra o original na mesma pose, faces viradas, silhueta nas 6 vistas.
#   graus <clipe>                             original em todos os quadros do clipe abrindo OS DOIS braços no ombro (eixo frente do peito):
#                                             +0, +10, +20, +30, +40, +50°; abdução do ombro pela mesma conta da Biomecanica.
#   v25                                       explica a silhueta do quadro V25 (+14°) na variante de forma <= 5 mm.
import sys, os, numpy as np
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import p11_pose as pp
pm = pp.pm; tr = pm.tr; m0 = pp.m0; pele = pp.pele; mn = pp.mn
nomes_pele, CL, ORDEM, _ = pp.ler_ossos()
PG = m0.po + pp.G.d; PS = pele.po + pp.S.d


def carregar(rot, f):
    """Variante exportada do Blender (ordem dos vértices do exportador) -> malha na ORDEM DO ASSET (pelo índice de origem 'orig'),
    com os triângulos e as classes do original. Só para variantes sem vértices novos."""
    z = np.load(f); o = z["orig"]; assert (o >= 0).all() and len(np.unique(o)) == m0.nv, "variante com vértices novos"
    pos = np.zeros((m0.nv, 3)); W = np.zeros((m0.nv, 4)); I = np.zeros((m0.nv, 4), int); pos[o] = z["pos"]; W[o] = z["W"]; I[o] = z["I"]
    return pm.MalhaArr(rot, pos, W, I, m0.tri, pp.a["bp"], m0.cls)


def bracos(nomes, lado): return [i for i, n in enumerate(nomes) if n.startswith(lado) and ("Arm" in n or "Hand" in n)]


def abrir_lado(A, graus, nomes, po_d, lado):
    """Como p11_pose.abrir, para o braço 'Left' ou 'Right': roda o braço (ArmTwist1 para baixo) em volta do eixo frente do peito, no
    sentido que afasta o cotovelo do tronco."""
    if graus == 0: return A
    A = A.reshape(len(nomes), 4, 3).copy(); i_sp = nomes.index("Spine2Bind"); i_om = nomes.index(lado + "ArmTwist1Bind")
    u = np.array([0, 0, 1.0]) @ A[i_sp][:3]; u /= np.linalg.norm(u); c = np.append(po_d[i_om], 1.0) @ A[i_om]
    fora = np.array([-1.0 if lado == "Left" else 1.0, 0, 0]) @ A[i_sp][:3]; fora /= np.linalg.norm(fora)
    i_cot = nomes.index(lado + "ForeArmTwist1Bind"); cot = np.append(po_d[i_cot], 1.0) @ A[i_cot]
    def rot(th):
        K = np.array([[0, -u[2], u[1]], [u[2], 0, -u[0]], [-u[1], u[0], 0]]); return np.eye(3) + np.sin(th) * K + (1 - np.cos(th)) * (K @ K)
    th = np.radians(graus); Rm = rot(th)
    if ((cot - c) @ Rm.T - (cot - c)) @ fora < 0: Rm = rot(-th)
    for b in bracos(nomes, lado): A[b][:3] = A[b][:3] @ Rm.T; A[b][3] = (A[b][3] - c) @ Rm.T + c
    return A.reshape(len(nomes) * 4, 3)


def abd(Ag, lado):
    """Abdução do ombro como na Biomecanica (asin do úmero projetado no eixo 'para fora' do peito), em graus."""
    A4 = Ag.reshape(25, 4, 3); J = lambda n: np.append(PG[pp.NOMES.index(n)], 1) @ A4[pp.NOMES.index(n)]
    a = J(lado + "ForeArmTwist1Bind") - J(lado + "ArmTwist1Bind"); a /= np.linalg.norm(a)
    fora = np.array([-1.0 if lado == "Left" else 1.0, 0, 0]) @ A4[pp.NOMES.index("Spine2Bind")][:3]; fora /= np.linalg.norm(fora)
    return float(np.degrees(np.arcsin(np.clip(a @ fora, -1, 1))))


def quadros_do(clipe):
    for k in ORDEM:
        if k[0] == clipe: yield k, pp.para_A(CL[k], pp.NOMES, m0.bp, pp.G.d), pp.para_A(CL[k], nomes_pele, pele.bp, pp.S.d)


def variante(rot, f, clipe):
    m1 = carregar(rot, f)
    mx = (np.linalg.norm(m1.R - m0.R, axis=1) > 1e-6) | (np.abs(m1.D - m0.D).max(1) > 1e-4); tm = mx[m0.tri].any(1); rep = pm.area3(m0.R, m0.tri)
    L = []
    for k, Ag, As in quadros_do(clipe):
        Q0 = m0.posar(Ag); Q1 = m1.posar(Ag); Sp = pp.S.posar(As)
        d0, p0 = pm.dentro_solda(m0, Q0); d1, p1 = pm.dentro_solda(m1, Q1)
        iz = np.where(pp.zona)[0]; w0 = np.abs(tr.voltas(Sp, pele.tri, Q0[iz])) > 0.5; w1 = np.abs(tr.voltas(Sp, pele.tri, Q1[iz])) > 0.5
        ax0 = int(pp.axila[iz[w0]].sum()); ax1 = int(pp.axila[iz[w1]].sum())
        ar_ = pm.area3(Q0, m0.tri); s0 = ar_ / rep; usa = tm & (s0 >= 0.5) & (s0 <= 2.0); r = (pm.area3(Q1, m0.tri) / np.maximum(ar_, 1e-15))[usa]
        vir = int((np.einsum("ij,ij->i", pm.nface(Q1, m0.tri), pm.nface(Q0, m0.tri)) < 0)[usa].sum())
        sil = pm.silhuetas(m0, Q0, m1, Q1); desl = float(np.linalg.norm(Q1 - Q0, axis=1).max())
        L.append((k[1], len(d0), p0, len(d1), p1, ax0, ax1, float(r.min()), float(r.max()), int(((r < 0.6) | (r > 1.6)).sum()), vir, max(sil.values()), max(sil, key=sil.get), desl))
        print("Q", rot, clipe, *[x if isinstance(x, (int, str)) else round(x, 4) for x in L[-1]], flush=True)
    n = len(L); A_ = np.array([[x[1], x[2], x[3], x[4], x[5], x[6], x[7], x[8], x[9], x[10], x[11], x[13]] for x in L])
    print(f"RESUMO | {rot} | {clipe} | {n} | manga×tronco: quadros com v dentro {int((A_[:,0]>0).sum())} → {int((A_[:,2]>0).sum())}; pior {int(A_[:,0].max())} v {A_[:,1].max()*1000:.1f} mm → {int(A_[:,2].max())} v {A_[:,3].max()*1000:.1f} mm | "
          f"pele na axila: quadros {int((A_[:,4]>0).sum())} → {int((A_[:,5]>0).sum())}; pior {int(A_[:,4].max())} → {int(A_[:,5].max())} v | área {A_[:,6].min():.2f}–{A_[:,7].max():.2f}; triângulos fora (pior quadro) {int(A_[:,8].max())}; viradas (pior) {int(A_[:,9].max())} | "
          f"silhueta: máx {A_[:,10].max():.1f} mm, quadros acima de 10 mm: {int((A_[:,10]>10).sum())} de {n} | maior deslocamento de vértice na pose {A_[:,11].max()*1000:.1f} mm |", flush=True)


def graus(clipe, lista=(0, 10, 20, 30, 40, 50)):
    eg = {l: None for l in ("Left", "Right")}
    for g in lista:
        nm = 0; pv = 0; pp_ = 0.0; npl = 0; ppl = 0; ab = []; n = 0
        for k, Ag, As in quadros_do(clipe):
            for lado in ("Left", "Right"): Ag = abrir_lado(Ag, g, pp.NOMES, PG, lado); As = abrir_lado(As, g, nomes_pele, PS, lado)
            r = pp.medir_quadro(Ag, As); n += 1; nm += r[0] > 0; pv = max(pv, r[0]); pp_ = max(pp_, r[1]); npl += r[2] > 0; ppl = max(ppl, r[2])
            ab += [abd(Ag, "Left"), abd(Ag, "Right")]
        print(f"GRAUS | {clipe} | +{g}° | manga×tronco: {nm} de {n} quadros, pior {pv} v {pp_*1000:.1f} mm | pele na axila: {npl} de {n} quadros, pior {ppl} v | abdução do ombro (Biomecanica) {min(ab):.0f}…{max(ab):.0f}° |", flush=True)


def v25():
    os.environ["P11_ABRIR"] = "14"; pm._QUADROS = None
    m1 = carregar("f5", os.path.join(AQ, "medidas", "pose14_forma5_previa.npz"))
    print(f"repouso: maior deslocamento {np.linalg.norm(m1.R - m0.R, axis=1).max()*1000:.2f} mm")
    for rot, est, A, Ap in pm.quadros():
        if rot == "bind": continue
        Q0 = m0.posar(A); Q1 = m1.posar(A); dv = np.linalg.norm(Q1 - Q0, axis=1)
        print(f"{rot}: maior deslocamento de vértice na pose {dv.max()*1000:.2f} mm; vértices com > 1 mm: {int((dv > 0.001).sum())}")
        V, fr = tr.vistas(m0, Q0)
        Sp = pm.pele_posar(Ap); iz = np.where(pp.zona)[0]; w = np.abs(tr.voltas(Sp, pele.tri, Q1[iz])) > 0.5; d1, p1 = pm.dentro_solda(m1, Q1)
        print(f"   manga×tronco {len(d1)} v; pele: na axila {int(pp.axila[iz[w]].sum())}, lista à parte {int(pp.FORA[iz[w]].sum())}, outros {int((~pp.axila[iz[w]] & ~pp.FORA[iz[w]]).sum())}")
        for nome, d in V.items():
            a_ = np.cross(d, [0, 1, 0]) if abs(d[1]) < 0.9 else np.cross(d, fr); a_ /= np.linalg.norm(a_); b_ = np.cross(d, a_)
            allQ = np.vstack([Q0, Q1]); ox, oy = (allQ @ a_).min() - 0.002, (allQ @ b_).min() - 0.002
            shape = (int(((allQ @ b_).max() - oy) / 0.001) + 4, int(((allQ @ a_).max() - ox) / 0.001) + 4)
            M0 = pm.mascara(Q0, m0.tri, a_, b_, ox, oy, shape); M1 = pm.mascara(Q1, m1.tri, a_, b_, ox, oy, shape)
            c0, c1 = tr.contorno(M0), tr.contorno(M1); d01 = cKDTree(c1).query(c0)[0]; d10 = cKDTree(c0).query(c1)[0]
            pix = int((M0 ^ M1).sum()); pior = c0[np.argmax(d01)] if d01.max() >= d10.max() else c1[np.argmax(d10)]
            # o ponto do contorno mais longe: está na borda de fora (silhueta) ou é um furo/vão interno que abriu ou fechou?
            import scipy.ndimage as ndi
            fora0 = ndi.binary_fill_holes(M0); fora1 = ndi.binary_fill_holes(M1)
            cf0, cf1 = tr.contorno(fora0), tr.contorno(fora1); ext = max(cKDTree(cf1).query(cf0)[0].max(), cKDTree(cf0).query(cf1)[0].max())
            print(f"   vista {nome:9s}: Hausdorff do contorno {max(d01.max(), d10.max()):5.1f} mm | só a borda de FORA (furos tapados) {ext:5.1f} mm | pixels que mudaram {pix} | "
                  f"furos/vãos internos: {int((fora0 & ~M0).sum())} → {int((fora1 & ~M1).sum())} px | 95% dos pontos do contorno ≤ {max(np.percentile(d01, 95), np.percentile(d10, 95)):.1f} mm")


if __name__ == "__main__":
    if sys.argv[1] == "variante": variante(sys.argv[2], sys.argv[3], sys.argv[4])
    elif sys.argv[1] == "graus": graus(sys.argv[2])
    elif sys.argv[1] == "v25": v25()
