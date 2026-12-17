"""Converte Mesh .asset (YAML de texto do Unity) para JSON que o Godot monta (ferramentas/montar_malhas_yaml.gd).
Uso: python converter_malhas_yaml.py <arquivo.asset> [...]   → PipaVerse-Godot-Export/malhas_yaml/<guid>_4300000.json
Só LÊ o projeto Unity. Saída no espaço do Godot (x espelhado, triângulos com a ordem invertida).
Canais do Unity: 0 posição, 1 normal, 2 tangente, 3 cor, 4.. uv0..; formatos: 0 float32, 1 float16, 2 unorm8."""
import sys, os, re, json, struct

R = r"D:\Pipa Verse\Pipa-Verse"
SAIDA = os.path.join(R, "PipaVerse-Godot-Export", "malhas_yaml")
os.makedirs(SAIDA, exist_ok=True)
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}


def ler_val(fmt, b, o):
    if fmt == 0: return struct.unpack_from("<f", b, o)[0]
    if fmt == 1: return struct.unpack_from("<e", b, o)[0]
    if fmt == 2: return b[o] / 255.0
    if fmt == 3: return max(-1.0, struct.unpack_from("<b", b, o)[0] / 127.0)
    if fmt == 4: return struct.unpack_from("<H", b, o)[0] / 65535.0
    if fmt == 5: return max(-1.0, struct.unpack_from("<h", b, o)[0] / 32767.0)
    raise ValueError("formato %d" % fmt)


def converter(arq):
    guid = re.search(r"guid: (\w+)", open(arq + ".meta", encoding="utf-8").read()).group(1)
    t = open(arq, encoding="utf-8").read()
    nv = int(re.search(r"m_VertexCount: (\d+)", t).group(1))
    canais = [tuple(int(x) for x in m) for m in re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", t)]
    dados = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", t).group(1))
    idxfmt = int(re.search(r"m_IndexFormat: (\d+)", t).group(1))
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", t).group(1))
    # passo e início de cada stream
    passos = {}
    for i, (st, off, fmt, dim) in enumerate(canais):
        if dim == 0:
            continue
        passos[st] = max(passos.get(st, 0), off + TAM[fmt] * (dim & 0xF))
    inicio = {}
    pos = 0
    for st in sorted(passos):
        inicio[st] = pos
        pos += passos[st] * nv
        pos = (pos + 15) // 16 * 16
    def canal(i):
        if i >= len(canais) or canais[i][3] == 0:
            return None
        st, off, fmt, dim = canais[i]
        dim &= 0xF
        out = []
        for v in range(nv):
            o = inicio[st] + v * passos[st] + off
            out.append([ler_val(fmt, dados, o + k * TAM[fmt]) for k in range(dim)])
        return out
    P = canal(0); N = canal(1); T = canal(2); C = canal(3); UV = canal(4)
    n_idx = len(ib) // (2 if idxfmt == 0 else 4)
    idx = list(struct.unpack_from("<%d%s" % (n_idx, "H" if idxfmt == 0 else "I"), ib, 0))
    # espelho em X e ordem dos triângulos invertida
    out = {"guid": guid, "nome": os.path.basename(arq)[:-6],
           "v": [[-p[0], p[1], p[2]] for p in P],
           "n": [[-n[0], n[1], n[2]] for n in N] if N else [],
           "t": [[-x[0], x[1], x[2], x[3] if len(x) > 3 else 1.0] for x in T] if T else [],
           "c": [(c + [1.0] * 4)[:4] for c in C] if C else [],
           "uv": [[u[0], 1.0 - u[1]] for u in UV] if UV else [],
           "i": []}
    for k in range(0, len(idx) - 2, 3):
        out["i"] += [idx[k], idx[k + 2], idx[k + 1]]
    json.dump(out, open(os.path.join(SAIDA, guid + "_4300000.json"), "w", encoding="utf-8"), separators=(",", ":"))
    mn = [min(p[k] for p in out["v"]) for k in range(3)]; mx = [max(p[k] for p in out["v"]) for k in range(3)]
    print("%s: %d vértices, %d tri, canais %s, caixa %s..%s" % (out["nome"], nv, len(out["i"]) // 3,
          [i for i, c in enumerate(canais) if c[3]], [round(x, 2) for x in mn], [round(x, 2) for x in mx]))


for a in sys.argv[1:]:
    converter(a)
