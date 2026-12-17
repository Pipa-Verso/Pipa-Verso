# P12 (25/11/2026) - testes que o p07_jogador_pele.cs NAO faz (ele so compara braco x tronco dentro da MESMA malha):
#  1) REPOUSO (pose de ligacao + forma menino): o moletom ja tem manga dentro do tronco parado?
#  2) CRUZADO: vertices da PELE visivel do braco (antebraco/mao: osso de maior peso com ForeArm ou Hand) dentro do tronco do
#     MOLETOM, e dentro do tronco+quadril da PELE, na pose de empinar (quadros 0..30), por numero de voltas > 0,5.
# Estimativa fora do Unity (mesmas ressalvas do p12_simular.py). Uso: python p12_cruzado.py
import sys, io, numpy as np
import p12_simular as S

def voltas_dentro(Q, T, pts):
    A, B, C = Q[T[:, 0]], Q[T[:, 1]], Q[T[:, 2]]; out = []
    for p in pts:
        a, b, c = A - p, B - p, C - p; la, lb, lc = np.linalg.norm(a, axis=1), np.linalg.norm(b, axis=1), np.linalg.norm(c, axis=1)
        num = np.einsum("ij,ij->i", a, np.cross(b, c)); den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, c) * lb + np.einsum("ij,ij->i", b, c) * la
        out.append(abs((2 * np.arctan2(num, den)).sum() / (4 * np.pi)) > 0.5)
    return np.array(out, bool)

if __name__ == "__main__":
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
    av = S.Avatar(); pele, mol = S.carregar(av, [("AvatarBase_recmdZ4c4ENEO817", [6]), ("ReeloWear_Moletom_M1", None)])
    # 1) repouso
    for m in (pele, mol):
        Q = m.base + m.W @ m.d; r = m.dentro(Q)
        print("REPOUSO %s: %d vertices de braco dentro do tronco; pior %.1f mm" % (m.rotulo, len(r), max([x[1] for x in r], default=0) * 1000))
    # 2) cruzado
    import p11_asset
    a = p11_asset.ler_asset(S.arquivo_do_guid(S.partes("AvatarBase_recmdZ4c4ENEO817")[6]["guid"]))
    dom = [pele.ossos[i] for i in a["I"][np.arange(pele.nv), a["W"].argmax(1)]]
    vis = np.array([("ForeArm" in n or "Hand" in n) for n in dom]); esq = np.array([n.startswith("Left") for n in dom])
    tq = np.array([any(k in n for k in ("Spine", "Hips", "UpLeg")) for n in dom]); Tpele = pele.tri[tq[pele.tri].all(1)]
    print("pele visivel do braco (antebraco+mao): %d vertices; tronco do moletom %d triangulos; tronco+quadril+coxa da pele %d triangulos" % (vis.sum(), len(mol.T), len(Tpele)))
    pior = [0, 0, 0, 0]
    for f in range(0, 31):
        D, P = av.posar(f); Qp = pele.posar(av, D, P); Qm = mol.posar(av, D, P)
        # so os vertices perto do tronco (caixa do tronco do moletom + 3 cm)
        lo, hi = Qm[mol.cls == 2].min(0) - 0.03, Qm[mol.cls == 2].max(0) + 0.03; idx = np.where(vis & ((Qp > lo) & (Qp < hi)).all(1))[0]
        dm = voltas_dentro(Qm, mol.T, Qp[idx]); dp = voltas_dentro(Qp, Tpele, Qp[idx])
        ne, nd = int((dm & esq[idx]).sum()), int((dm & ~esq[idx]).sum()); pe, pd = int((dp & esq[idx]).sum()), int((dp & ~esq[idx]).sum())
        pior = [max(pior[0], ne), max(pior[1], nd), max(pior[2], pe), max(pior[3], pd)]
        if f % 5 == 0 or ne + nd + pe + pd: print("q%02d: pele do braco dentro do tronco do MOLETOM esq %d / dir %d; dentro do tronco/quadril da PELE esq %d / dir %d" % (f, ne, nd, pe, pd))
    print("PIOR nos quadros 0-30: moletom esq %d / dir %d; pele esq %d / dir %d" % tuple(pior))

    # 3) PELE COM O RECORTE do jogo (AvatarMontado.Recortar: tira os triangulos da pele escondidos pelas pecas vestidas; os
    #    vertices ficam). Pecas do save do Eduardo. O medidor testa TODOS os vertices de braco (mesmo os sem triangulo) contra
    #    os triangulos de tronco que sobraram; aqui saem os dois numeros: todos os vertices e so os que ainda tem triangulo.
    import re, struct
    def escondidos(peca):
        t = io.open(S.PECAS + peca + ".asset", encoding="utf-8").read()
        masc = re.search(r"partesMasculino:\s*\n\s*- malha", t) is not None
        m = re.search(r"\n  escondeBaseMasculino: ([0-9a-f]*)", t) if masc else re.search(r"\n  escondeBase: ([0-9a-f]*)", t)
        h = m.group(1) if m else ""; return set(struct.unpack("<%di" % (len(h) // 8), bytes.fromhex(h))) if h else set()
    esc = set()
    for pc in ("ReeloWear_Moletom_M1", "WardrobeGear_recnwFj2R1lC6rJhF", "WardrobeGear_d506d6266ee70d95", "ReeloWear_Tenis_T2"):
        e = escondidos(pc); k6 = [k for k in e if 6000000 <= k < 7000000]; print("recorte: %s esconde %d triangulos (%d da pele _6)" % (pc, len(e), len(k6))); esc |= e
    fica = np.array([(6000000 + t) not in esc for t in range(len(pele.tri))]); tri_fica = pele.tri[fica]
    com_tri = np.zeros(pele.nv, bool); com_tri[tri_fica.ravel()] = True
    c = pele.cls[tri_fica]; T2 = tri_fica[(c == 2).all(1)]
    cost = np.zeros(pele.nv, bool); cost[tri_fica[(c == 1).any(1) & (c == 2).any(1)].ravel()] = True; viz = cost.copy(); viz[tri_fica[cost[tri_fica].any(1)].ravel()] = True
    print("pele _6 com o recorte: %d de %d triangulos ficam; triangulos de tronco %d (sem recorte %d); vertices de braco com triangulo %d de %d"
          % (fica.sum(), len(pele.tri), len(T2), len(pele.T), (com_tri & (pele.cls == 1)).sum(), (pele.cls == 1).sum()))
    nq = [0, 0, 0, 0.0]
    for f in range(0, 31):
        D, P = av.posar(f); Q = pele.posar(av, D, P); cand = np.where((pele.cls == 1) & ~viz)[0]
        if len(T2) == 0: break
        tv = Q[pele.cls == 2]; lo, hi = tv.min(0) - 0.02, tv.max(0) + 0.02; cand = cand[((Q[cand] > lo) & (Q[cand] < hi)).all(1)]
        d = voltas_dentro(Q, T2, Q[cand]); n_todos = int(d.sum()); n_vis = int((d & com_tri[cand]).sum())
        pr = max([float(np.sqrt(((tv - Q[i]) ** 2).sum(1).min())) for i in cand[d]], default=0.0)
        if n_todos: nq[0] += 1; nq[1] = max(nq[1], n_todos); nq[2] = max(nq[2], n_vis); nq[3] = max(nq[3], pr); print("  q%02d: pele recortada, %d vertices dentro (%d com triangulo visivel), %.1f mm; ossos %s" % (f, n_todos, n_vis, pr * 1000, sorted(set(dom[i] for i in cand[d]))))
    print("PELE COM RECORTE, quadros 0-30: %d quadros com vertice dentro; max %d vertices (%d visiveis); pior %.1f mm" % (nq[0], nq[1], nq[2], nq[3] * 1000))
    # o vertice da pele INTEIRA que entra nos quadros 29-30: onde fica e se esta escondido
    D, P = av.posar(30); r = pele.dentro(pele.posar(av, D, P))
    for i, prof, e in r:
        ts = np.where((pele.tri == i).any(1))[0]
        print("pele inteira q30: vertice %d, osso %s, %.1f mm; triangulos dele %d, escondidos pelo recorte %d" % (i, dom[i], prof * 1000, len(ts), int((~fica[ts]).sum())))
