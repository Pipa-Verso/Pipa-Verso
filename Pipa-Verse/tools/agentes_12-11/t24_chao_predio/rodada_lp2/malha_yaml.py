# -*- coding: utf-8 -*-
"""Lê malha .asset do Unity (YAML, texto) — só leitura: vértices (pos) e triângulos. Uso como módulo: ler(caminho, fileID=None)."""
import re, struct, numpy as np
def ler(caminho, fid=None):
    t = open(caminho, encoding="utf-8", errors="replace").read()
    blocos = re.split(r"\n--- !u!", t)
    for b in blocos:
        if not re.match(r"43 &", b) and not b.startswith("%YAML") and "Mesh:" not in b[:200]: continue
        if fid is not None and not re.match(r"43 &%s\b" % re.escape(str(fid)), b): continue
        if "m_VertexData" not in b: continue
        nome = re.search(r"m_Name: (.*)", b).group(1)
        vc = int(re.search(r"m_VertexCount: (\d+)", b).group(1))
        ch = re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", b)
        data = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1))
        # stride do stream 0 (formato 0 = float32 4 bytes, 1 = float16)
        tam = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
        stride = sum(tam[int(f)] * (int(d) & 0xF) for s, o, f, d in ch if int(s) == 0)
        s0, o0, f0, d0 = map(int, ch[0])
        pos = np.zeros((vc, 3))
        for i in range(vc):
            pos[i] = struct.unpack_from("<3f", data, i * stride + o0)
        ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1))
        fmt = int(re.search(r"m_IndexFormat: (\d)", b).group(1)) if "m_IndexFormat" in b else 0
        idx = np.frombuffer(ib, dtype=np.uint32 if fmt == 1 else np.uint16).astype(np.int64)
        return nome, pos, idx[: len(idx) // 3 * 3].reshape(-1, 3)
    raise ValueError("malha não achada")
