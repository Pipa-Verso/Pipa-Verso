# Item 9 (lote 01/12) — grava as malhas novas de sinalização DIRETO no texto YAML dos .asset (Unity FECHADO, lei 02/12).
# Mesmo arquivo, mesmo guid/.meta, mesmo layout de vértice (pos 3 + normal 3 + tangente 4 + uv 2, float32, stride 48), índices 16 bits.
# Só grava se o md5 ainda for o lido na conta; cópia de antes em antes/. Uso: python gravar_malhas.py [--aplicar | --desfazer]
import os, sys, re, struct, hashlib, shutil, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
LN = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\ReeloCity\MalhaViaria\LN_R1"
ALVOS = [("R1_MalhaViaria_Sinalizacao_branca.asset", "e1bcc7338ecbce3e529e9695caa9a63b", "l09_branca.bin"),
         ("R1_MalhaViaria_Sinalizacao_amarela.asset", "9e18290bc592f2ed15d960bfd5dde780", "l09_amarela.bin")]
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
f6 = lambda x: ("%.9g" % float(x))

def ler_bin(p):
    f = open(p, "rb"); nv, nf = struct.unpack("<ii", f.read(8)); A = np.frombuffer(f.read(nv * nf * 4), np.float32).reshape(nv, nf)
    ns = struct.unpack("<i", f.read(4))[0]; subs = []
    for _ in range(ns):
        c = struct.unpack("<i", f.read(4))[0]; subs.append(np.frombuffer(f.read(c * 4), np.int32).astype(np.int64))
    return A, subs

def aabb(P):
    if len(P) == 0: return (0, 0, 0), (0, 0, 0)
    lo, hi = P.min(0), P.max(0); return (lo + hi) / 2, (hi - lo) / 2

def montar_txt(txt, A, subs):
    assert A.shape[1] == 12 and len(A) < 65536
    ib = b"".join(s.astype(np.uint16).tobytes() for s in subs).hex()
    blocos = []; fb = 0
    for s in subs:
        if len(s): fv, vc = int(s.min()), int(s.max() - s.min() + 1); c, e = aabb(A[s, :3])
        else: fv, vc, c, e = 0, 0, (0, 0, 0), (0, 0, 0)
        blocos.append("  - serializedVersion: 2\n    firstByte: %d\n    indexCount: %d\n    topology: 0\n    baseVertex: 0\n    firstVertex: %d\n    vertexCount: %d\n"
                      "    localAABB:\n      m_Center: {x: %s, y: %s, z: %s}\n      m_Extent: {x: %s, y: %s, z: %s}\n" % (fb, len(s), fv, vc, *map(f6, c), *map(f6, e)))
        fb += len(s) * 2
    a = txt.index("  m_SubMeshes:\n") + len("  m_SubMeshes:\n"); b = txt.index("  m_Shapes:\n")
    n_ant = txt[a:b].count("  - serializedVersion: 2\n"); assert n_ant == len(subs), (n_ant, len(subs))
    txt = txt[:a] + "".join(blocos) + txt[b:]
    txt = re.sub(r"^  m_IndexFormat: \d+$", "  m_IndexFormat: 0", txt, count=1, flags=re.M)
    txt = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + ib, txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_VertexCount: \d+$", "    m_VertexCount: %d" % len(A), txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_DataSize: \d+$", "    m_DataSize: %d" % (len(A) * 48), txt, count=1, flags=re.M)
    txt = re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + A.astype(np.float32).tobytes().hex(), txt, count=1, flags=re.M)
    usados = np.unique(np.concatenate([s for s in subs if len(s)])); c, e = aabb(A[usados, :3])
    txt = re.sub(r"  m_LocalAABB:\n    m_Center: \{[^}]*\}\n    m_Extent: \{[^}]*\}\n",
                 lambda _: "  m_LocalAABB:\n    m_Center: {x: %s, y: %s, z: %s}\n    m_Extent: {x: %s, y: %s, z: %s}\n" % (*map(f6, c), *map(f6, e)), txt, count=1)
    return txt

def conferir(txt, A, subs):
    sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
    tmp = os.path.join(AQUI, "saida", "novo", "_conf.asset"); open(tmp, "w", encoding="utf-8", newline="\n").write(txt)
    m = MU.ler(tmp); os.remove(tmp)
    assert m["nv"] == len(A) and m["stride"] == 48 and np.allclose(m["pos"], A[:, :3])
    for s, sm in zip(subs, m["subs"]):
        ind = m["idx"][sm["firstByte"] // 2:][:sm["indexCount"]] + sm["baseVertex"]; assert np.array_equal(ind, s)
    return "ok (%d vértices, %s índices)" % (m["nv"], [len(s) for s in subs])

modo = sys.argv[1] if len(sys.argv) > 1 else "--simular"
for nome, h0, binf in ALVOS:
    p = os.path.join(LN, nome); copia = os.path.join(AQUI, "antes", nome)
    if modo == "--desfazer":
        if os.path.exists(copia) and md5(copia) == h0: shutil.copyfile(copia, p); print(nome, "desfeito ->", md5(p))
        continue
    h = md5(p)
    if h != h0: print(nome, "RECUSADO: md5", h, "≠", h0, "(mudou depois da conta)"); continue
    txt = open(p, encoding="utf-8", newline="").read()
    A, subs = ler_bin(os.path.join(AQUI, "saida", "novo", binf))
    novo = montar_txt(txt, A, subs)
    print(nome, "conferência:", conferir(novo, A, subs))
    if modo == "--aplicar":
        if not os.path.exists(copia): shutil.copyfile(p, copia)
        open(p, "w", encoding="utf-8", newline="").write(novo)
        print(nome, "GRAVADO md5", h0, "->", md5(p))
