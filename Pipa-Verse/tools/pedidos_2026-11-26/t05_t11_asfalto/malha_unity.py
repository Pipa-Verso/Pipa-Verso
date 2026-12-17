# -*- coding: utf-8 -*-
"""Leitor de Mesh do Unity serializado em texto (.asset, serializedVersion 10-12), fora do Unity.

ler_malha(caminho) -> {"nome", "sub": [(tri_indices ndarray (n,3))...], "pos": ndarray (v,3), "uv0": ndarray|None}
"""
import re
import numpy as np

_TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
_DT = {0: "<f4", 1: "<f2", 2: "u1", 3: "i1", 4: "<u2", 5: "<i2", 6: "u1", 7: "i1",
       8: "<u2", 9: "<i2", 10: "<u4", 11: "<i4"}


def _hex(txt, chave):
    m = re.search(chave + r": ([0-9a-fA-F]*)\s*$", txt, re.M)
    return bytes.fromhex(m.group(1)) if m and m.group(1) else b""


def ler_malha(caminho):
    with open(caminho, encoding="utf-8", errors="ignore") as f:
        txt = f.read()
    nome = re.search(r"m_Name: (.*)", txt).group(1).strip()
    subs = []
    for m in re.finditer(r"firstByte: (\d+)\n\s*indexCount: (\d+)\n\s*topology: (\d+)\n\s*baseVertex: (\d+)", txt):
        subs.append(tuple(int(x) for x in m.groups()))
    fmt_idx = int(re.search(r"m_IndexFormat: (\d+)", txt).group(1))
    ib = _hex(txt, "m_IndexBuffer")
    idx = np.frombuffer(ib, dtype="<u2" if fmt_idx == 0 else "<u4")
    vd = re.search(r"m_VertexData:(.*?)_typelessdata: ([0-9a-fA-F]*)", txt, re.S)
    cab, dados = vd.group(1), bytes.fromhex(vd.group(2))
    nv = int(re.search(r"m_VertexCount: (\d+)", cab).group(1))
    canais = [tuple(int(x) for x in c) for c in
              re.findall(r"- stream: (\d+)\n\s*offset: (\d+)\n\s*format: (\d+)\n\s*dimension: (\d+)", cab)]
    # passo e inicio de cada stream (streams alinhados em 16 bytes)
    passos = {}
    for (s, o, f, d) in canais:
        if d:
            passos[s] = max(passos.get(s, 0), o + _TAM[f] * (d & 0xF))
    inicio, acc = {}, 0
    for s in sorted(passos):
        acc = (acc + 15) // 16 * 16
        inicio[s] = acc
        acc += passos[s] * nv

    def canal(i):
        if i >= len(canais):
            return None
        s, o, f, d = canais[i]
        d &= 0xF
        if not d:
            return None
        arr = np.frombuffer(dados, dtype=np.uint8, count=passos[s] * nv, offset=inicio[s]).reshape(nv, passos[s])
        bruto = np.ascontiguousarray(arr[:, o:o + _TAM[f] * d])
        return bruto.view(_DT[f]).reshape(nv, d).astype(np.float64)

    pos = canal(0)
    uv0 = canal(4)
    tris = []
    for (fb, ic, topo, bv) in subs:
        a = idx[fb // (2 if fmt_idx == 0 else 4): fb // (2 if fmt_idx == 0 else 4) + ic].astype(np.int64) + bv
        tris.append(a.reshape(-1, 3) if topo == 0 else np.zeros((0, 3), np.int64))
    return {"nome": nome, "sub": tris, "pos": pos, "uv0": uv0}
