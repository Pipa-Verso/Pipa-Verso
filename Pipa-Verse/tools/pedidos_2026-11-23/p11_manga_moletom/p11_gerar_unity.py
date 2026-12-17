# P11 (25/11/2026) — SÓ DEPOIS DO "APROVADO" DO EDUARDO. Python do sistema. NÃO grava em Assets.
# A partir do .npz que o Blender exportou do Moletom_CORRIGIDO aprovado (p11_exportar.exportar), gera para CADA variante da peça
# (WardrobeGear_rec7sgn6TKR4EGZHs_m_10 e _10: mesma topologia, UV e pesos; a forma difere até 5,9 mm) um arquivo
# tools/pedidos_2026-11-23/p11_manga_moletom/saida_unity/<nome>.malha.json com tudo o que a malha do Unity precisa:
#   vertices, normals, tangents, colors, uv0 (4 componentes), boneWeights (4 ossos, soma 1), triangles.
# As bindposes, o nome, o GUID e o fileID do asset NÃO mudam: o importador do Unity (P11_ImportarMangaMoletom.cs) só troca a
# geometria dentro do asset existente.
# Regras:
#   - vértice original que não saiu do lugar e não mudou de peso: tudo igual ao asset (posição, normal, tangente, cor, UV, pesos);
#   - vértice original que mexeu / vértice novo: posição = posição da variante (interpolada no triângulo de origem, pelo UV) +
#     o deslocamento aprovado; normal = normal lisa da superfície nova (soldada); tangente = recalculada pelo UV, com o sinal (w)
#     do triângulo de origem; cor e UV(z,w) = interpolados do triângulo de origem.
# Uso: python p11_gerar_unity.py medidas/final_m_10.npz
import sys, os, json, numpy as np
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import p11_asset
MAL = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/AvatarProprio/Malhas"
REF = "WardrobeGear_rec7sgn6TKR4EGZHs_m_10"; VARIANTES = ["WardrobeGear_rec7sgn6TKR4EGZHs_m_10", "WardrobeGear_rec7sgn6TKR4EGZHs_10"]


def pai_ponto(uv0, tri0, pts):
    from scipy.spatial import cKDTree
    c0 = uv0[tri0].mean(1); kd = cKDTree(c0); A, B, C = uv0[tri0[:, 0]], uv0[tri0[:, 1]], uv0[tri0[:, 2]]
    den = (B[:, 1] - C[:, 1]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - B[:, 0]) * (A[:, 1] - C[:, 1]); out = []
    for p in pts:
        _, js = kd.query(p, k=min(32, len(tri0))); melhor = (1e9, -1, None)
        for j in js:
            if abs(den[j]) < 1e-14: continue
            l1 = ((B[j, 1] - C[j, 1]) * (p[0] - C[j, 0]) + (C[j, 0] - B[j, 0]) * (p[1] - C[j, 1])) / den[j]
            l2 = ((C[j, 1] - A[j, 1]) * (p[0] - C[j, 0]) + (A[j, 0] - C[j, 0]) * (p[1] - C[j, 1])) / den[j]
            fora = max(0, -l1) + max(0, -l2) + max(0, l1 + l2 - 1)
            if fora < melhor[0]: melhor = (fora, j, np.array([l1, l2, 1 - l1 - l2]))
            if fora < 1e-9: break
        out.append(melhor)
    return out


def normais_lisas(pos, tri, solda):
    """Normal por vértice soldado, ponderada pela área/ângulo dos triângulos (igual à normal lisa do Blender)."""
    ns = int(solda.max()) + 1; acc = np.zeros((ns, 3)); P = pos
    for k in range(3):
        a, b, c = tri[:, k], tri[:, (k + 1) % 3], tri[:, (k + 2) % 3]
        u, v = P[b] - P[a], P[c] - P[a]; n = np.cross(u, v); nn = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-20)
        ang = np.arccos(np.clip(np.einsum("ij,ij->i", u, v) / np.maximum(np.linalg.norm(u, axis=1) * np.linalg.norm(v, axis=1), 1e-20), -1, 1))
        np.add.at(acc, solda[a], nn * ang[:, None])
    acc /= np.maximum(np.linalg.norm(acc, axis=1, keepdims=True), 1e-20); return acc[solda]


def tangentes(pos, uv, tri, nrm):
    tan = np.zeros((len(pos), 3)); bit = np.zeros((len(pos), 3))
    p0, p1, p2 = pos[tri[:, 0]], pos[tri[:, 1]], pos[tri[:, 2]]; w0, w1, w2 = uv[tri[:, 0]], uv[tri[:, 1]], uv[tri[:, 2]]
    e1, e2 = p1 - p0, p2 - p0; s1, s2 = w1[:, 0] - w0[:, 0], w2[:, 0] - w0[:, 0]; t1, t2 = w1[:, 1] - w0[:, 1], w2[:, 1] - w0[:, 1]
    den = s1 * t2 - s2 * t1; r = np.where(np.abs(den) > 1e-20, 1 / np.where(np.abs(den) > 1e-20, den, 1), 0)
    sd = (e1 * t2[:, None] - e2 * t1[:, None]) * r[:, None]; td = (e2 * s1[:, None] - e1 * s2[:, None]) * r[:, None]
    for k in range(3): np.add.at(tan, tri[:, k], sd); np.add.at(bit, tri[:, k], td)
    t = tan - nrm * np.einsum("ij,ij->i", nrm, tan)[:, None]; t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-20)
    w = np.where(np.einsum("ij,ij->i", np.cross(nrm, t), bit) < 0, -1.0, 1.0)
    return np.hstack([t, w[:, None]])


def gerar(f_npz, saida_dir):
    z = np.load(f_npz); ref = p11_asset.ler_asset(os.path.join(MAL, REF + ".asset")); os.makedirs(saida_dir, exist_ok=True)
    orig = z["orig"]; o = orig >= 0; nv = len(orig); tri = z["tri"]; uv = z["uv"][:, :2]; solda = z["solda"]
    pais = pai_ponto(ref["uv"][:, :2], ref["tri"], uv)                      # triângulo de origem de cada vértice (pelo UV)
    interp = lambda arr: np.array([bar @ arr[ref["tri"][j]] for (_, j, bar) in pais])
    base_ref = interp(ref["pos"]); base_ref[o] = ref["pos"][orig[o]]
    desl = z["pos"] - base_ref                                               # deslocamento aprovado (zero onde nada mudou)
    Dref = np.zeros((ref["nv"], len(ref["bp"])))
    for k in range(4): np.add.at(Dref, (np.arange(ref["nv"]), ref["I"][:, k]), ref["W"][:, k])
    Dn = np.zeros((nv, len(ref["bp"])))
    for k in range(4): np.add.at(Dn, (np.arange(nv), z["I"][:, k]), z["W"][:, k])
    peso_igual = np.zeros(nv, bool); peso_igual[o] = np.abs(Dn[o] - Dref[orig[o]]).max(1) < 1e-4
    parado = o & (np.linalg.norm(desl, axis=1) < 1e-6)
    rel = {}
    for nome in VARIANTES:
        a = p11_asset.ler_asset(os.path.join(MAL, nome + ".asset"))
        assert a["nv"] == ref["nv"] and np.array_equal(a["tri"], ref["tri"]) and np.allclose(a["uv"], ref["uv"]), "variante com outra topologia"
        base = interp(a["pos"]); base[o] = a["pos"][orig[o]]; pos = base + desl
        nl = normais_lisas(pos, tri, solda); nrm = nl.copy(); nrm[parado] = a["nrm"][orig[parado]]
        tg = tangentes(pos, uv, tri, nrm); sinal = np.sign(interp(a["tan"][:, 3:4]).ravel()); sinal[sinal == 0] = 1; tg[:, 3] = sinal
        tg[parado] = a["tan"][orig[parado]]
        cor = np.rint(interp(a["cor"])).clip(0, 255); cor[o] = a["cor"][orig[o]]
        uv4 = np.hstack([uv, interp(a["uv"][:, 2:4])]); uv4[o] = a["uv"][orig[o]]
        W = z["W"].copy(); I = z["I"].copy()
        k = o & peso_igual; W[k] = a["W"][orig[k]]; I[k] = a["I"][orig[k]]
        d = {"nome": nome, "vertices": pos.round(7).tolist(), "normals": nrm.round(6).tolist(), "tangents": tg.round(6).tolist(),
             "colors": cor.astype(int).tolist(), "uv0": uv4.round(7).tolist(), "weights": W.round(6).tolist(), "bones": I.astype(int).tolist(),
             "triangles": tri.astype(int).ravel().tolist(), "bindposes": len(a["bp"]), "vertices_antes": int(a["nv"]), "triangulos_antes": int(len(a["tri"]))}
        with open(os.path.join(saida_dir, nome + ".malha.json"), "w") as fo: json.dump(d, fo)
        rel[nome] = {"vertices": nv, "triangulos": len(tri), "parados_identicos": int(parado.sum()), "mexidos_ou_novos": int((~parado).sum()),
                     "maior_deslocamento_mm": float(np.linalg.norm(desl, axis=1).max() * 1000),
                     "conferencia_parados_pos_dif": float(np.abs(pos[parado] - a["pos"][orig[parado]]).max())}
    return rel


if __name__ == "__main__":
    print(json.dumps(gerar(sys.argv[1], os.path.join(AQ, "saida_unity")), indent=1, ensure_ascii=False))
