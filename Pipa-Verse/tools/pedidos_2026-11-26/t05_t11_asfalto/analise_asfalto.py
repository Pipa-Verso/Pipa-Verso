# -*- coding: utf-8 -*-
"""T05/T11 - analise do asfalto da ReeloCity pela conta (fora do Unity, so leitura).

Entrada: indice.json (indice_cena.py). Saida: relatorio no stdout + asfalto_pecas.json.
Para cada renderer com material de asfalto: matriz de mundo, triangulos do submesh de asfalto,
densidade/rotacao da UV0 (metros por repeticao), e sobreposicao com OUTROS pedacos de asfalto
(grade de 1 m no plano XZ: mesma celula coberta por 2 pecas com |dy| <= 5 cm = coplanar/pisca).
"""
import json, os, re, sys, math, collections
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malha_unity import ler_malha

ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
RX_ASF = re.compile(r"asfal|asphalt|road", re.I)
CEL = 1.0


def mat_trs(pos, rot, esc):
    x, y, z, w = rot
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    M = np.eye(4)
    M[:3, :3] = R * np.array(esc)
    M[:3, 3] = pos
    return M


def main(ind, saida):
    d = json.load(open(ind, encoding="utf-8"))
    g, go, tr, mf = d["guids"], d["go"], d["tr"], d["mf"]
    tr_by_go = {v["go"]: k for k, v in tr.items()}
    mf_by_go = {v["go"]: v for v in mf.values()}

    def mundo(gid):
        M = np.eye(4); t = tr_by_go.get(gid); nomes = []; ok = True
        ativo = True
        while t and t != "0":
            if t not in tr:
                ok = False; break
            T = tr[t]
            if go.get(T["go"], {}).get("ativo") == "0":
                ativo = False
            M = mat_trs(T["pos"], T["rot"], T["esc"]) @ M
            nomes.append(go.get(T["go"], {}).get("nome") or "?")
            t = T["pai"]
        return M, "/".join(reversed(nomes)), ok, ativo

    pecas = []
    cache = {}
    for rid, r in d["mr"].items():
        nomes = [os.path.basename(g.get(x, "?")) if x else "-" for x in r["mats"]]
        slots = [i for i, n in enumerate(nomes) if RX_ASF.search(n)]
        if not slots:
            continue
        m = mf_by_go.get(r["go"])
        if not m or not m["mesh"] or not m["mesh"][1]:
            print("SEM MALHA", rid, nomes); continue
        caminho = g.get(m["mesh"][1])
        M, nome, ok, ativo = mundo(r["go"])
        if not ativo or r["ativo"] == "0":
            print("INATIVO (nao desenha):", nome, nomes); continue
        if caminho not in cache:
            cache[caminho] = ler_malha(os.path.join(ASSETS, caminho)) if caminho.endswith(".asset") else None
        ml = cache[caminho]
        if ml is None:
            print("MALHA NAO-.asset", caminho); continue
        pw = (np.c_[ml["pos"], np.ones(len(ml["pos"]))] @ M.T)[:, :3]
        for s in slots:
            si = min(s, len(ml["sub"]) - 1)
            tri = ml["sub"][si]
            if not len(tri):
                continue
            # UV: metros por unidade de UV e angulo do eixo U no mundo (por triangulo, mediana)
            info = {}
            if ml["uv0"] is not None:
                a, b, c = pw[tri[:, 0]], pw[tri[:, 1]], pw[tri[:, 2]]
                ua, ub, uc = ml["uv0"][tri[:, 0]], ml["uv0"][tri[:, 1]], ml["uv0"][tri[:, 2]]
                e1, e2 = b - a, c - a
                d1, d2 = ub - ua, uc - ua
                det = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]
                ok3 = np.abs(det) > 1e-9
                inv = 1.0 / np.where(ok3, det, 1)
                dPdu = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) * inv[:, None]
                mu = np.linalg.norm(dPdu, axis=1)[ok3]
                ang = np.degrees(np.arctan2(dPdu[ok3, 2], dPdu[ok3, 0]))
                if len(mu):
                    info = {"m_por_uv": float(np.median(mu)), "ang_u": float(np.median(ang)),
                            "m_por_uv_p10": float(np.percentile(mu, 10)), "m_por_uv_p90": float(np.percentile(mu, 90))}
            pecas.append({"rid": rid, "go": r["go"], "nome": nome, "ok": ok, "mat": nomes[s], "slot": s,
                          "malha": caminho, "ntri": int(len(tri)), "pw": pw, "tri": tri, **info,
                          "lod": "LOD1" in nome or "LOD2" in nome or nome.endswith("_COL")})

    # ---- sobreposicao (grade XZ de 1 m), so pecas visiveis (sem LOD1/LOD2)
    grade = collections.defaultdict(list)
    for k, p in enumerate(pecas):
        if p["lod"]:
            continue
        pw, tri = p["pw"], p["tri"]
        A, B, C = pw[tri[:, 0]], pw[tri[:, 1]], pw[tri[:, 2]]
        n = np.cross(B - A, C - A)
        ny = np.abs(n[:, 1]) / (np.linalg.norm(n, axis=1) + 1e-12)
        for t in np.nonzero(ny > 0.7)[0]:
            xs = (A[t, 0], B[t, 0], C[t, 0]); zs = (A[t, 2], B[t, 2], C[t, 2])
            x0, x1 = math.floor(min(xs) / CEL), math.floor(max(xs) / CEL)
            z0, z1 = math.floor(min(zs) / CEL), math.floor(max(zs) / CEL)
            if (x1 - x0 + 1) * (z1 - z0 + 1) > 400000:
                continue
            X, Z = np.meshgrid(np.arange(x0, x1 + 1), np.arange(z0, z1 + 1))
            px, pz = (X.ravel() + 0.3711) * CEL, (Z.ravel() + 0.6173) * CEL  # deslocado: centro de celula nunca cai em aresta
            ax, az, bx, bz, cx, cz = A[t, 0], A[t, 2], B[t, 0], B[t, 2], C[t, 0], C[t, 2]
            den = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz)
            if abs(den) < 1e-12:
                continue
            l1 = ((bz - cz) * (px - cx) + (cx - bx) * (pz - cz)) / den
            l2 = ((cz - az) * (px - cx) + (ax - cx) * (pz - cz)) / den
            l3 = 1 - l1 - l2
            dentro = (l1 > 1e-7) & (l2 > 1e-7) & (l3 > 1e-7)
            if not dentro.any():
                continue
            y = l1 * A[t, 1] + l2 * B[t, 1] + l3 * C[t, 1]
            for xi, zi, yy in zip(X.ravel()[dentro], Z.ravel()[dentro], y[dentro]):
                grade[(xi, zi)].append((k, float(yy)))

    par_cop = collections.Counter(); par_cam = collections.Counter(); auto = collections.Counter()
    cop_cel = collections.defaultdict(list)
    total = 0
    for cel, lst in grade.items():
        total += 1
        ks = {}
        for k, y in lst:
            ks.setdefault(k, []).append(y)
        # mesma peca com 2 camadas coplanares
        for k, ys in ks.items():
            ys = sorted(ys)
            if any(abs(ys[i + 1] - ys[i]) <= 0.05 for i in range(len(ys) - 1)):
                auto[k] += 1
        kl = sorted(ks)
        for i in range(len(kl)):
            for j in range(i + 1, len(kl)):
                dy = min(abs(a - b) for a in ks[kl[i]] for b in ks[kl[j]])
                if dy <= 0.05:
                    par_cop[(kl[i], kl[j])] += 1; cop_cel[(kl[i], kl[j])].append(cel)
                elif dy <= 0.40:
                    par_cam[(kl[i], kl[j])] += 1

    print("=== PECAS DE ASFALTO (%d slots em %d renderers) ===" % (len(pecas), len({p['rid'] for p in pecas})))
    por_mat = collections.Counter(p["mat"] for p in pecas if not p["lod"])
    print("por material (visiveis):", dict(por_mat))
    print("\n=== UV0 (metros por repeticao de UV x escala do material) ===")
    for p in sorted(pecas, key=lambda p: p["nome"]):
        if p["lod"] or "m_por_uv" not in p:
            continue
        print("%-80s %-26s tri=%6d  m/uv=%7.2f (p10 %.2f p90 %.2f)  angU=%7.1f" % (
            p["nome"][-80:], p["mat"], p["ntri"], p["m_por_uv"], p["m_por_uv_p10"], p["m_por_uv_p90"], p["ang_u"]))
    print("\n=== COPLANARES ENTRE PECAS (|dy|<=5 cm, m2 = celulas de 1 m) ===")
    for (a, b), c in par_cop.most_common():
        cx = np.mean([x for x, _ in cop_cel[(a, b)]]); cz = np.mean([z for _, z in cop_cel[(a, b)]])
        print("%6d m2  %s [%s]  X  %s [%s]   centro~(%.0f, %.0f)" % (c, pecas[a]["nome"], pecas[a]["mat"], pecas[b]["nome"], pecas[b]["mat"], cx, cz))
    print("\n=== CAMADAS (5 cm < dy <= 40 cm) ===")
    for (a, b), c in par_cam.most_common(40):
        print("%6d m2  %s  X  %s" % (c, pecas[a]["nome"], pecas[b]["nome"]))
    print("\n=== MESMA PECA COM 2 CAMADAS COPLANARES ===")
    for k, c in auto.most_common():
        print("%6d m2  %s [%s]" % (c, pecas[k]["nome"], pecas[k]["mat"]))
    print("\ncelulas com asfalto:", total)
    json.dump([{k: v for k, v in p.items() if k not in ("pw", "tri")} for p in pecas] +
              [{"coplanar": [pecas[a]["nome"], pecas[b]["nome"], c]} for (a, b), c in par_cop.items()],
              open(saida, "w", encoding="utf-8"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
