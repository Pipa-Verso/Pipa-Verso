# P11 (25/11/2026) — leitor do asset de malha do Unity (YAML), SEM scipy (roda dentro do Blender e fora).
# Mesmo método do leitor do P07 (tools/pedidos_2026-11-23/p07_pipas_fio/tronco_roupa.py, classe Malha), mas lendo TODOS os
# canais: posição, normal, tangente, cor, UV0 (4 componentes), pesos (4) e índices de osso (4), triângulos e bindposes.
# Espaço: o do Unity (x lado, y cima, z frente; mão esquerda). Conversão p/ Blender em unity_para_blender().
import re, struct, numpy as np

TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
FMT = {0: "f", 1: "e", 2: "B", 4: "H", 6: "B", 8: "H", 10: "I"}
RXBP = (r"- e00: (\S+)\n\s*e01: (\S+)\n\s*e02: (\S+)\n\s*e03: (\S+)\n\s*e10: (\S+)\n\s*e11: (\S+)\n\s*e12: (\S+)\n\s*e13: (\S+)"
        r"\n\s*e20: (\S+)\n\s*e21: (\S+)\n\s*e22: (\S+)\n\s*e23: (\S+)\n\s*e30: (\S+)\n\s*e31: (\S+)\n\s*e32: (\S+)\n\s*e33: (\S+)")
CANAIS = {0: "pos", 1: "nrm", 2: "tan", 3: "cor", 4: "uv", 12: "W", 13: "I"}


def ler_asset(f):
    txt = open(f, encoding="utf-8").read()
    campo = lambda n: re.search(r"\n\s*" + n + r":\s*([0-9a-f]+)", txt).group(1)
    nv = int(re.search(r"m_VertexCount: (\d+)", txt).group(1))
    bp = np.array([[float(x) for x in m.groups()] for m in re.finditer(RXBP, txt)]).reshape(-1, 4, 4)
    data = bytes.fromhex(campo("_typelessdata")); ib = bytes.fromhex(campo("m_IndexBuffer"))
    bl = txt[txt.index("m_Channels:"):txt.index("m_DataSize:")]
    ch = [tuple(int(x) for x in m) for m in re.findall(r"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", bl)]
    passo = {}
    for st, o, fm, d in ch:
        if d: passo[st] = max(passo.get(st, 0), o + TAM[fm] * (d & 15))
    ini = {}; p = 0
    for st in sorted(passo): p = (p + 15) // 16 * 16; ini[st] = p; p += passo[st] * nv
    out = {"nv": nv, "bp": bp, "nome": re.search(r"m_Name: (\S+)", txt).group(1), "canais": ch, "passo": passo}
    for c, nome in CANAIS.items():
        st, o, fm, d = ch[c]; d &= 15
        if not d: continue
        a = np.array([struct.unpack_from("<%d%s" % (d, FMT[fm]), data, ini[st] + i * passo[st] + o) for i in range(nv)], float)
        out[nome] = a; out["fmt_" + nome] = fm
    W = out["W"] / (65535.0 if out["fmt_W"] == 4 else 255.0 if out["fmt_W"] == 2 else 1.0)
    out["W"] = W / W.sum(1, keepdims=True); out["I"] = out["I"].astype(int)
    idx16 = int(re.search(r"m_IndexFormat: (\d+)", txt).group(1)) == 0
    out["tri"] = np.array(struct.unpack_from("<%d%s" % (len(ib) // (2 if idx16 else 4), "H" if idx16 else "I"), ib)).reshape(-1, 3)
    out["po"] = np.array([np.linalg.inv(M)[:3, 3] for M in bp])      # posição de cada osso na pose de ligação
    return out


def unity_para_blender(v):
    """Unity (x, y, z) -> Blender (-x, -z, y): x lado (esquerda do avatar = +x no Blender, como em FormaCorpo), -y frente, z cima.
    Troca de mão: os triângulos invertem a ordem (a, b, c) -> (a, c, b)."""
    v = np.asarray(v, float); return np.stack([-v[..., 0], -v[..., 2], v[..., 1]], -1)


def blender_para_unity(v):
    v = np.asarray(v, float); return np.stack([-v[..., 0], v[..., 2], -v[..., 1]], -1)


if __name__ == "__main__":
    import sys
    a = ler_asset(sys.argv[1])
    print(a["nome"], "nv", a["nv"], "tri", len(a["tri"]), "ossos", len(a["bp"]), {k: a[k].shape for k in ("pos", "nrm", "tan", "cor", "uv", "W", "I")})
    print("bbox", a["pos"].min(0).round(3), a["pos"].max(0).round(3))
    print("uv min/max", a["uv"].min(0).round(3), a["uv"].max(0).round(3), "cor únicos", np.unique(a["cor"], axis=0)[:5])
    # vértices coincidentes (costuras de UV/normal)
    k = np.unique(np.round(a["pos"], 6), axis=0); print("posições únicas", len(k))
    for i, p in enumerate(a["po"]): print(i, p.round(3), "n_dom", int((a["I"][np.arange(a["nv"]), a["W"].argmax(1)] == i).sum()))
