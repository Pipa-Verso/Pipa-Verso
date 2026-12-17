# Leitor dos dumps da multidão (tools/multidao/dump/<ficha>.bin, gravados por ue/rs/multidao_gravar.cs).
import numpy as np, struct
def ler(caminho):
    b = open(caminho, 'rb').read(); o = 0
    nv, F = struct.unpack_from('<ii', b, o); o += 8
    dur, quad = struct.unpack_from('<ff', b, o); o += 8
    uv = np.frombuffer(b, '<f4', nv * 2, o).reshape(nv, 2).copy(); o += nv * 8
    ns, = struct.unpack_from('<i', b, o); o += 4
    subs = []
    for _ in range(ns):
        n, = struct.unpack_from('<i', b, o); o += 4
        subs.append(np.frombuffer(b, '<i4', n, o).reshape(-1, 3).copy()); o += n * 4
    fr = np.frombuffer(b, '<f4', F * nv * 6, o).reshape(F, nv, 6).copy()
    return dict(nv=nv, F=F, dur=dur, quadril=quad, uv=uv, subs=subs, P=fr[:, :, :3], N=fr[:, :, 3:])
