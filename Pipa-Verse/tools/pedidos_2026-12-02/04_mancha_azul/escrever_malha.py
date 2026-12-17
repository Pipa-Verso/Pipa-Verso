import re, numpy as np
# Copiado de tools/pedidos_2026-11-29/i07b_calcadas/gerar_b.py (escrever) — regrava o Mesh YAML com o layout dele.
def escrever(txt, V, N, TG, UV, subs):
    """regrava o Mesh (YAML) com o layout de canais DELE (float32): pos, normal, tangente, cor, uv0..; submalhas na ordem."""
    ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", txt)]
    nv = len(V); cols = []; stride = 0
    for i, (s, off, fmt, dim) in enumerate(ch):
        if dim == 0: continue
        if fmt != 0 or s != 0: raise SystemExit("layout não float32/stream 0: " + str(ch))
        stride = max(stride, off + 4 * dim)
    buf = np.zeros((nv, stride // 4), np.float32)
    for i, (s, off, fmt, dim) in enumerate(ch):
        if dim == 0: continue
        src = {0: V, 1: N, 2: TG, 3: np.ones((nv, 4))}.get(i, np.hstack([UV, np.zeros((nv, 2))]) if i >= 4 else None)
        buf[:, off // 4: off // 4 + dim] = np.asarray(src)[:, :dim]
    fmt_i = 1 if nv > 65535 else 0; dt = np.uint32 if fmt_i else np.uint16; tam = 4 if fmt_i else 2
    sm = ""; fb = 0; ib = b""
    for T in subs:
        T = np.asarray(T, dtype=np.int64).reshape(-1, 3)
        if len(T): u = np.unique(T); c = (V[u].min(0) + V[u].max(0)) / 2; e = (V[u].max(0) - V[u].min(0)) / 2; fv, vc = int(u.min()), int(u.max() - u.min() + 1)
        else: c = e = np.zeros(3); fv = vc = 0
        sm += ("  - serializedVersion: 2\n    firstByte: %d\n    indexCount: %d\n    topology: 0\n    baseVertex: 0\n    firstVertex: %d\n"
               "    vertexCount: %d\n    localAABB:\n      m_Center: {x: %.9g, y: %.9g, z: %.9g}\n      m_Extent: {x: %.9g, y: %.9g, z: %.9g}\n") % (
               fb, T.size, fv, vc, c[0], c[1], c[2], e[0], e[1], e[2])
        ib += T.astype(dt).tobytes(); fb += T.size * tam
    c = (V.min(0) + V.max(0)) / 2 if nv else np.zeros(3); e = (V.max(0) - V.min(0)) / 2 if nv else np.zeros(3)
    txt = re.sub(r"  m_SubMeshes:\n(?:  - serializedVersion: 2\n(?:    .*\n)+?      m_Extent: \{[^}]*\}\n)+", lambda _: "  m_SubMeshes:\n" + sm, txt, count=1)
    txt = re.sub(r"^  m_IndexFormat: \d+$", "  m_IndexFormat: %d" % fmt_i, txt, count=1, flags=re.M)
    txt = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + ib.hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_VertexCount: \d+$", "    m_VertexCount: %d" % nv, txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_DataSize: \d+$", "    m_DataSize: %d" % buf.nbytes, txt, count=1, flags=re.M)
    txt = re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + buf.tobytes().hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"(  m_LocalAABB:\n    m_Center: )\{[^}]*\}(\n    m_Extent: )\{[^}]*\}",
                 lambda m: m.group(1) + "{x: %.9g, y: %.9g, z: %.9g}" % tuple(c) + m.group(2) + "{x: %.9g, y: %.9g, z: %.9g}" % tuple(e), txt, count=1)
    return txt

