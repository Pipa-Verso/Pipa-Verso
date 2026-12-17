# Leitura e REESCRITA de malhas Mesh (!u!43) de .asset YAML do Unity (mesmo formato que o T03 le/grava).
# Le: vertex buffer inteiro (todas as streams/canais), indices por submalha. Grava: acrescenta vertices no FIM de cada
# stream (mesmo layout, mesmos canais, streams alinhadas a 16 bytes como o Unity), troca o m_IndexBuffer, os campos das
# submalhas (firstByte/indexCount/firstVertex/vertexCount), m_VertexCount, m_DataSize e, se passar de 65535, m_IndexFormat.
# m_LocalAABB (malha e submalhas) NAO muda: todo vertice novo fica dentro de um triangulo que ja existia.
import re, numpy as np
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
rxsub = re.compile(r"(- serializedVersion: 2\s*\n\s*firstByte: )(\d+)(\s*\n\s*indexCount: )(\d+)(\s*\n\s*topology: )(\d+)"
                   r"(\s*\n\s*baseVertex: )(\d+)(\s*\n\s*firstVertex: )(\d+)(\s*\n\s*vertexCount: )(\d+)")
rxch = re.compile(r"- stream: (\d+)\s*\n\s*offset: (\d+)\s*\n\s*format: (\d+)\s*\n\s*dimension: (\d+)")

def indice_docs(txt):
    heads = list(re.finditer(r"^--- !u!(\d+) &(-?\d+)", txt, re.M))
    return {int(h.group(2)): (h.end(), heads[i+1].start() if i+1 < len(heads) else len(txt)) for i, h in enumerate(heads) if h.group(1) == "43"}

def achar_doc(docs, fid):
    if fid in docs: return fid
    return next(iter(docs)) if len(docs) == 1 else None

class Malha:
    def __init__(self, c):
        self.c = c
        self.nome = re.search(r"m_Name: (.*)", c).group(1).strip()
        self.f32 = int(re.search(r"m_IndexFormat: (\d)", c).group(1)) == 1
        mib = re.search(r"m_IndexBuffer: ?([0-9a-f]*)", c)
        self.ind = np.frombuffer(bytes.fromhex(mib.group(1)), dtype=np.uint32 if self.f32 else np.uint16).astype(np.int64)
        self.subs = [[int(m.group(k)) for k in (2, 4, 6, 8, 10, 12)] for m in rxsub.finditer(c[:c.index("m_Shapes:")])]
        vd = c[c.index("m_VertexData:"):]
        self.nv = int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
        self.chans = [tuple(int(x) for x in ch) for ch in rxch.findall(vd[:vd.index("m_DataSize")])]
        for s, o, f, d in self.chans:
            if d: assert f == 0, (self.nome, "canal nao float32")
        self.strides = {}
        for s, o, f, d in self.chans:
            if d: self.strides[s] = max(self.strides.get(s, 0), o + TAM[f] * (d & 0xF))
        data = bytes.fromhex(re.search(r"_typelessdata: ?([0-9a-f]*)", vd).group(1))
        self.streams = {}; base = 0
        for s in sorted(self.strides):
            n = self.strides[s] * self.nv
            self.streams[s] = np.frombuffer(data, dtype=np.uint8, count=n, offset=base).reshape(self.nv, self.strides[s]).copy()
            base = (base + n + 15) // 16 * 16
        assert self.chans[0][3] & 0xF == 3

    def canal(self, k):
        s, o, f, d = self.chans[k]
        return self.streams[s][:, o:o + 4 * (d & 0xF)].copy().view(np.float32).reshape(self.nv, d & 0xF).astype(np.float64)

    def pos(self): return self.canal(0)

    def tris(self, si):
        """triangulos (indices GLOBAIS de vertice) da submalha si; vazio se nao for triangulo"""
        fb, ic, top, bv, fv, vc = self.subs[si]
        if top != 0: return np.zeros((0, 3), np.int64)
        k = fb // (4 if self.f32 else 2)
        return self.ind[k:k + ic].reshape(-1, 3) + bv

    def gravar(self, novos_vert, novas_tris):
        """novos_vert: lista de (i0, i1, i2, w0, w1, w2) = vertice novo interpolado pela coordenada baricentrica do triangulo
        original (i0,i1,i2). novas_tris: {si: (M,3) indices GLOBAIS} com a lista COMPLETA de triangulos da submalha si.
        -> texto novo do documento."""
        c = self.c; nn = len(novos_vert); nv2 = self.nv + nn
        # vertex buffer: interpola cada canal (posicao, normal, tangente, cor, uv); normal/tangente renormalizadas
        for s in self.streams:
            st = self.streams[s]
            novo = np.zeros((nn, st.shape[1]), np.uint8)
            if nn:
                I = np.array([v[:3] for v in novos_vert], np.int64); W = np.array([v[3:] for v in novos_vert], np.float64)
                novo[:] = st[I[:, 0]]   # bytes que nao sao canal (se houver) = do vertice 0
                for k, (s2, o, f, d) in enumerate(self.chans):
                    if not d or s2 != s: continue
                    dim = d & 0xF
                    A = st[:, o:o + 4 * dim].copy().view(np.float32).reshape(self.nv, dim).astype(np.float64)
                    v = A[I[:, 0]] * W[:, :1] + A[I[:, 1]] * W[:, 1:2] + A[I[:, 2]] * W[:, 2:3]
                    if k == 1:
                        L = np.linalg.norm(v, axis=1, keepdims=True); v = np.where(L > 1e-12, v / np.maximum(L, 1e-12), A[I[:, 0]])
                    if k == 2:
                        L = np.linalg.norm(v[:, :3], axis=1, keepdims=True)
                        v[:, :3] = np.where(L > 1e-12, v[:, :3] / np.maximum(L, 1e-12), A[I[:, 0], :3]); v[:, 3] = A[I[:, 0], 3]
                    novo[:, o:o + 4 * dim] = v.astype(np.float32).view(np.uint8).reshape(nn, 4 * dim)
            self.streams[s] = np.concatenate([st, novo])
        blob = bytearray()
        for s in sorted(self.streams):
            blob += self.streams[s].tobytes()
            while len(blob) % 16: blob += b"\0"
        # tira o enchimento depois da ultima stream (o Unity grava m_DataSize = soma exata quando ha 1 stream)
        exato = 0
        for s in sorted(self.streams):
            exato = (exato + 15) // 16 * 16 if exato else 0
            exato += self.streams[s].size
        blob = bytes(blob[:exato])
        # indices
        f32 = self.f32 or nv2 > 65535
        tb = 4 if f32 else 2
        listas = []; ns = []
        for si, (fb, ic, top, bv, fv, vc) in enumerate(self.subs):
            if top != 0:
                k = fb // (4 if self.f32 else 2); listas.append(self.ind[k:k + ic]); ns.append((ic, top, bv, fv, vc)); continue
            t = novas_tris.get(si, self.tris(si))
            loc = np.asarray(t, np.int64).ravel() - bv
            assert len(loc) == 0 or (loc.min() >= 0 and (f32 or loc.max() < 65536)), (self.nome, si)
            if len(loc):
                g = loc + bv; fv2 = min(fv, int(g.min())); vc2 = max(fv + vc, int(g.max()) + 1) - fv2
            else: fv2, vc2 = fv, vc
            listas.append(loc); ns.append((len(loc), top, bv, fv2, vc2))
        fb = 0; subs2 = []
        for (ic, top, bv, fv, vc) in ns: subs2.append((fb, ic, top, bv, fv, vc)); fb += ic * tb
        allidx = np.concatenate(listas) if listas else np.zeros(0, np.int64)
        hexi = allidx.astype(np.uint32 if f32 else np.uint16).tobytes().hex()
        mib = re.search(r"m_IndexBuffer: ?([0-9a-f]*)", c)
        c = c[:mib.start(1)] + hexi + c[mib.end(1):]
        it = iter(subs2); ini = c.index("m_Shapes:")
        def rep(m):
            f = next(it); g = list(m.groups())
            g[1], g[3], g[5], g[7], g[9], g[11] = (str(x) for x in f)
            return "".join(g)
        c = rxsub.sub(rep, c[:ini], count=len(self.subs)) + c[ini:]
        if f32 and not self.f32: c = re.sub(r"m_IndexFormat: 0", "m_IndexFormat: 1", c, count=1)
        i0 = c.index("m_VertexData:")
        vd = c[i0:]
        vd = re.sub(r"m_VertexCount: \d+", f"m_VertexCount: {nv2}", vd, count=1)
        vd = re.sub(r"m_DataSize: \d+", f"m_DataSize: {len(blob)}", vd, count=1)
        m = re.search(r"_typelessdata: ?([0-9a-f]*)", vd)
        vd = vd[:m.start(1)] + blob.hex() + vd[m.end(1):]
        return c[:i0] + vd
