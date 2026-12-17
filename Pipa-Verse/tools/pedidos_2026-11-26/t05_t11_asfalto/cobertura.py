# -*- coding: utf-8 -*-
"""T05/T11 - se um pedaco de asfalto sair, o que fica por baixo/por cima em cada celula? (conta fora do Unity)

Uso: python cobertura.py indice.json "Caminho/Do/Objeto" [mais objetos]
Para cada celula de 1 m coberta pelo objeto alvo (faces para cima), procura nas OUTRAS malhas ativas da cena
(.asset lidos com malha_unity) uma face para cima no intervalo [y_alvo - 0,10 m, y_alvo + 6 m].
  coberta por asfalto   = outra peca com material de asfalto nesse intervalo, |dy| <= 5 cm
  coberta por outra coisa = calcada, lote, piso, predio etc. por cima (o alvo nao aparece ali)
  descoberta            = nada por cima -> se o alvo sair abre buraco (mostra o que ha por baixo, ate 1 m)
Malhas que nao sao .asset (fbx/glb de prefabs) entram so como contagem (nao lidas).
"""
import json, os, re, sys, math, collections
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malha_unity import ler_malha
from analise_asfalto import mat_trs, ASSETS, RX_ASF

OFX, OFZ = 0.3711, 0.6173


def aabb_cab(caminho):
    """m_LocalAABB do cabecalho do .asset sem ler a malha toda."""
    with open(caminho, encoding="utf-8", errors="ignore") as f:
        cab = f.read(200000)
    # m_LocalAABB fica DEPOIS dos buffers (longe do cabecalho em malha grande): usa a uniao dos localAABB das
    # submalhas, que ficam no comeco do arquivo
    caixas = re.findall(r"m_Center: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}\n\s*m_Extent: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", cab)
    caixas = [[float(x) for x in c] for c in caixas if any(float(e) for e in c[3:])]
    if not caixas:
        return None
    v = np.array(caixas)
    lo = (v[:, :3] - v[:, 3:]).min(0); hi = (v[:, :3] + v[:, 3:]).max(0)
    return (lo + hi) / 2, (hi - lo) / 2


def rasterizar(pw, tri, x0, x1, z0, z1, cb):
    A, B, C = pw[tri[:, 0]], pw[tri[:, 1]], pw[tri[:, 2]]
    n = np.cross(B - A, C - A)
    ny = n[:, 1] / (np.linalg.norm(n, axis=1) + 1e-12)
    for t in np.nonzero(np.abs(ny) > 0.7)[0]:
        xs = (A[t, 0], B[t, 0], C[t, 0]); zs = (A[t, 2], B[t, 2], C[t, 2])
        if max(xs) < x0 or min(xs) > x1 or max(zs) < z0 or min(zs) > z1:
            continue
        ix0, ix1 = math.floor(max(min(xs), x0)), math.floor(min(max(xs), x1))
        iz0, iz1 = math.floor(max(min(zs), z0)), math.floor(min(max(zs), z1))
        X, Z = np.meshgrid(np.arange(ix0, ix1 + 1), np.arange(iz0, iz1 + 1))
        px, pz = X.ravel() + OFX, Z.ravel() + OFZ
        ax, az, bx, bz, cx, cz = A[t, 0], A[t, 2], B[t, 0], B[t, 2], C[t, 0], C[t, 2]
        den = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz)
        if abs(den) < 1e-12:
            continue
        l1 = ((bz - cz) * (px - cx) + (cx - bx) * (pz - cz)) / den
        l2 = ((cz - az) * (px - cx) + (ax - cx) * (pz - cz)) / den
        l3 = 1 - l1 - l2
        ok = (l1 > 1e-7) & (l2 > 1e-7) & (l3 > 1e-7)
        y = l1 * A[t, 1] + l2 * B[t, 1] + l3 * C[t, 1]
        for xi, zi, yy in zip(X.ravel()[ok], Z.ravel()[ok], y[ok]):
            cb((int(xi), int(zi)), float(yy), ny[t] > 0)


def main(ind, alvos):
    d = json.load(open(ind, encoding="utf-8"))
    g, go, tr, mf = d["guids"], d["go"], d["tr"], d["mf"]
    tr_by_go = {v["go"]: k for k, v in tr.items()}
    mf_by_go = {v["go"]: v for v in mf.values()}
    def mundo(gid):
        M = np.eye(4); t = tr_by_go.get(gid); nomes = []; ativo = True
        while t and t != "0" and t in tr:
            T = tr[t]
            if go.get(T["go"], {}).get("ativo") == "0":
                ativo = False
            if T["pos"] is None or T["rot"] is None or T["esc"] is None:
                ativo = False; break   # transform sem TRS legivel (raro): fica fora da conta
            M = mat_trs(T["pos"], T["rot"], T["esc"]) @ M
            nomes.append(go.get(T["go"], {}).get("nome") or "?"); t = T["pai"]
        return M, "/".join(reversed(nomes)), ativo
    rends = []
    for rid, r in d["mr"].items():
        m = mf_by_go.get(r["go"])
        if not m or not m["mesh"] or not m["mesh"][1] or r["ativo"] == "0":
            continue
        M, nome, ativo = mundo(r["go"])
        if not ativo:
            continue
        rends.append((rid, r, g.get(m["mesh"][1], ""), M, nome))
    cache = {}
    for alvo in alvos:
        tgt = [x for x in rends if x[4] == alvo]
        if not tgt:
            print("ALVO NAO ACHADO", alvo); continue
        rid, r, cam, M, nome = tgt[0]
        ml = ler_malha(os.path.join(ASSETS, cam))
        pw = (np.c_[ml["pos"], np.ones(len(ml["pos"]))] @ M.T)[:, :3]
        celulas = {}
        for tri in ml["sub"]:
            if len(tri):
                rasterizar(pw, tri, -1e9, 1e9, -1e9, 1e9, lambda k, y, cima: celulas.__setitem__(k, y) if cima else None)
        xs = [k[0] for k in celulas]; zs = [k[1] for k in celulas]
        x0, x1, z0, z1 = min(xs) - 1, max(xs) + 1, min(zs) - 1, max(zs) + 1
        print("\n=== ALVO %s  (%s)  %d m2 de faces para cima, x %d..%d z %d..%d" % (nome, cam, len(celulas), x0, x1, z0, z1))
        cobre_asf = collections.defaultdict(set); cobre_out = collections.defaultdict(set); abaixo = collections.defaultdict(list)
        nao_lidas = collections.Counter()
        for rid2, r2, cam2, M2, nome2 in rends:
            if rid2 == rid:
                continue
            if not cam2.endswith(".asset"):
                p = M2[:3, 3]
                if x0 - 50 <= p[0] <= x1 + 50 and z0 - 50 <= p[2] <= z1 + 50:
                    nao_lidas[os.path.splitext(cam2)[1] or "?"] += 1
                continue
            ab = aabb_cab(os.path.join(ASSETS, cam2))
            if ab is None:
                continue
            c, e = ab
            cantos = np.array([[c[0] + sx * e[0], c[1] + sy * e[1], c[2] + sz * e[2], 1] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]) @ M2.T
            if cantos[:, 0].max() < x0 or cantos[:, 0].min() > x1 or cantos[:, 2].max() < z0 or cantos[:, 2].min() > z1:
                continue
            if cantos[:, 1].max() < -2 or cantos[:, 1].min() > 8:
                continue
            if cam2 not in cache:
                try:
                    cache[cam2] = ler_malha(os.path.join(ASSETS, cam2))
                except Exception as ex:
                    print("  falha lendo", cam2, ex); cache[cam2] = None
            ml2 = cache[cam2]
            if ml2 is None or ml2["pos"] is None:
                continue
            pw2 = (np.c_[ml2["pos"], np.ones(len(ml2["pos"]))] @ M2.T)[:, :3]
            mats = [os.path.basename(g.get(x, "?")) if x else "-" for x in r2["mats"]]
            for si, tri in enumerate(ml2["sub"]):
                if not len(tri):
                    continue
                asf = any(RX_ASF.search(mats[s]) for s in range(len(mats)) if min(s, len(ml2["sub"]) - 1) == si)
                def cb(k, y, cima, asf=asf, nome2=nome2):
                    ty = celulas.get(k)
                    if ty is None or not cima:
                        return
                    dy = y - ty
                    if asf and abs(dy) <= 0.05:
                        cobre_asf[k].add(nome2)
                    elif 0.005 < dy <= 6.0:
                        cobre_out[k].add(nome2)          # por cima: o alvo nao aparece ali
                    elif -0.10 <= dy <= 0.005:
                        abaixo[k].append(nome2)          # logo abaixo/no mesmo nivel: e o que apareceria se o alvo sair
                    elif -1.0 <= dy < -0.10 and False:
                        abaixo[k].append(nome2)
                rasterizar(pw2, tri, x0, x1, z0, z1, cb)
        so_asf = [k for k in celulas if k in cobre_asf]
        so_out = [k for k in celulas if k not in cobre_asf and k in cobre_out]
        desc = [k for k in celulas if k not in cobre_asf and k not in cobre_out]
        print("  coberta por outro ASFALTO (|dy|<=5 cm): %d m2" % len(so_asf))
        print("  coberta por outra coisa POR CIMA (>0,5 cm; calcada/lote/piso/predio): %d m2" % len(so_out))
        print("  DESCOBERTA (o alvo e o que se ve; se sair aparece o de baixo): %d m2" % len(desc))
        quem = collections.Counter(n for k in so_out for n in cobre_out[k])
        print("  maiores coberturas 'outra coisa':", quem.most_common(12))
        emb = collections.Counter(n for k in desc for n in set(abaixo.get(k, [])))
        print("  logo abaixo das descobertas (ate 10 cm):", emb.most_common(8), " sem nada embaixo: %d m2" % sum(1 for k in desc if not abaixo.get(k)))
        if desc:
            dx = np.array(desc)
            print("  descobertas x %d..%d z %d..%d" % (dx[:, 0].min(), dx[:, 0].max(), dx[:, 1].min(), dx[:, 1].max()))
            # agrupa as descobertas em blocos de 10 m para localizar
            blocos = collections.Counter((k[0] // 10 * 10, k[1] // 10 * 10) for k in desc)
            print("  blocos 10 m mais descobertos:", blocos.most_common(15))
        print("  renderers com malha nao-.asset perto (nao lidos):", dict(nao_lidas))
        json.dump({"alvo": nome, "desc": desc}, open(os.path.join(os.environ.get("TMPDIR_T05", "."), "desc_%s.json" % nome.replace("/", "_")), "w"))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
