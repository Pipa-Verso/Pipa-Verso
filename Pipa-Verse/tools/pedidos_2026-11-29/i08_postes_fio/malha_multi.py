# lê UMA malha (pelo fileID) de um .asset Unity com várias malhas (YAML) -> posições (stream 0), triângulos por submalha
import re, numpy as np
FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
def ler(caminho, fid):
    tx = open(caminho, encoding="utf-8").read()
    i = tx.index(f"--- !u!43 &{fid}\n"); j = tx.find("--- !u!", i + 10); tx = tx[i:j if j > 0 else None]
    nv = int(re.search(r"m_VertexCount: (\d+)", tx).group(1)); st = 0
    for s_, o_, f_, d_ in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", tx):
        if int(s_) == 0 and int(d_) & 15: st = max(st, int(o_) + FMT[int(f_)] * (int(d_) & 15))
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", tx).group(1)), np.uint8); st = min(st, len(raw) // nv)
    P = np.frombuffer(raw[: nv * st].reshape(nv, st)[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)
    fmt = int(re.search(r"m_IndexFormat: (\d+)", tx).group(1)); I = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", tx).group(1)), np.uint32 if fmt == 1 else np.uint16).astype(np.int64)
    subs = []
    for fb, ic, tp, bv in re.findall(r"firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: (\d+)\n\s+baseVertex: (\d+)", tx):
        s0 = int(fb) // (4 if fmt == 1 else 2); subs.append(I[s0:s0 + int(ic)].reshape(-1, 3) + int(bv))
    return P, subs
