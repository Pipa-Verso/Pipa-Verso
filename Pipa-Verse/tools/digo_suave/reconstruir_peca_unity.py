# 02/12/2026 — Reconstrói uma peça do Digo (boné, roupa, tênis) no Unity a partir da versão SUBDIVIDIDA feita à mão no
# Blender (forma "Digo" aplicada, Subdivision Surface aplicado, Shade Smooth; exportada em OBJ).
#
# Grava no MESMO .asset (mesmo GUID e fileID: o prefab e o DigoRoupaDoDia continuam apontando para ele): vértices,
# normais, UV, tangentes, pesos/ossos, índices, caixas (AABB). Bindposes e nomes de ossos não mudam.
#   - alinhamento Blender->Unity: pela peça BASE (antes da subdivisão) contra a malha atual do Unity (ICP);
#   - pesos: dos 4 vértices originais mais próximos (média ponderada pela distância, 4 maiores ossos, normalizados);
#   - outros canais que a malha tenha (UV2, cor...): copiados do vértice original mais próximo.
#
# Uso:  python -I reconstruir_peca_unity.py <PECA_BASE.obj> <PECA_SUB.obj> <NomeDoAsset>            -> simula
#       python -I reconstruir_peca_unity.py <PECA_BASE.obj> <PECA_SUB.obj> <NomeDoAsset> --gravar   -> grava (2 projetos)
import os, re, sys, shutil, itertools
import numpy as np
from scipy.spatial import cKDTree

RAIZ = "//DESKTOP-NSEI3JI/Pipa Verse/"
PASTA_OBJ = RAIZ + "Pipa-Verse/Avatar/Digo_suave_2026-12-02/"
REL_PASTA = "Assets/PipaVerse/Personagens/digo_genies2/Malhas/"
PROJETOS = [
    (RAIZ + "PipaVerse-Web/", RAIZ + "PipaVerse-Web/_X_backup/antes_correcoes_2026-12-01/"),
    (RAIZ + "Pipa-Verse/PipaVerse-Unity63/", RAIZ + "Pipa-Verse/PipaVerse-Unity63/Backups/antes_correcoes_2026-12-01/"),
]
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
DT = {0: "<f4", 1: "<f2", 2: "u1", 3: "i1", 4: "<u2", 5: "<i2", 6: "u1", 7: "i1", 8: "<u2", 9: "<i2", 10: "<u4", 11: "<i4"}
POS, NOR, TAN, COR, UV0, PESO, OSSO = 0, 1, 2, 3, 4, 12, 13


def ler_obj(caminho):
    v, vt, vn, faces = [], [], [], []
    for linha in open(caminho, encoding="utf-8", errors="replace"):
        if linha.startswith("v "):
            v.append([float(x) for x in linha.split()[1:4]])
        elif linha.startswith("vt "):
            vt.append([float(x) for x in linha.split()[1:3]])
        elif linha.startswith("vn "):
            vn.append([float(x) for x in linha.split()[1:4]])
        elif linha.startswith("f "):
            cantos = []
            for c in linha.split()[1:]:
                p = c.split("/")
                cantos.append((int(p[0]) - 1, int(p[1]) - 1 if len(p) > 1 and p[1] else -1, int(p[2]) - 1 if len(p) > 2 and p[2] else -1))
            faces.append(cantos)
    return np.array(v), np.array(vt) if vt else None, np.array(vn) if vn else None, faces


def vertices_unity(v, vt, vn, faces):
    """Vértices 'à la Unity': um por combinação (posição, UV, normal); triângulos em leque."""
    chave, verts, tris = {}, [], []
    for f in faces:
        ids = []
        for c in f:
            if c not in chave:
                chave[c] = len(verts)
                verts.append(c)
            ids.append(chave[c])
        for i in range(1, len(ids) - 1):
            tris.append((ids[0], ids[i], ids[i + 1]))
    verts = np.array(verts)
    pos = v[verts[:, 0]]
    uv = vt[verts[:, 1]] if vt is not None else np.zeros((len(verts), 2))
    nor = vn[verts[:, 2]] if vn is not None else None
    return pos, uv, nor, np.array(tris, dtype=np.int64)


class Malha:
    def __init__(self, caminho):
        self.caminho = caminho
        self.t = open(caminho, encoding="utf-8").read()
        t = self.t
        self.n = int(re.search(r"\n    m_VertexCount: (\d+)", t).group(1))
        bloco = re.search(r"\n    m_Channels:\n((?:    - stream: \d+\n      offset: \d+\n      format: \d+\n      dimension: \d+\n)+)", t).group(1)
        self.canais = [tuple(int(x) for x in m) for m in re.findall(r"stream: (\d+)\n      offset: (\d+)\n      format: (\d+)\n      dimension: (\d+)", bloco)]
        m = re.search(r"\n    _typelessdata: ([0-9a-fA-F]*)", t)
        dados = bytes.fromhex(m.group(1))
        self.passos = {}
        for s, off, fmt, dim in self.canais:
            if dim & 0xF:
                self.passos[s] = max(self.passos.get(s, 0), off + TAM[fmt] * (dim & 0xF))
        self.inicio, pos = {}, 0
        for s in sorted(self.passos):
            pos = (pos + 15) // 16 * 16
            self.inicio[s] = pos
            pos += self.passos[s] * self.n
        assert pos == len(dados), ("layout", pos, len(dados))
        self.attr = {}
        for i, (s, off, fmt, dim) in enumerate(self.canais):
            d = dim & 0xF
            if not d:
                continue
            bruto = np.frombuffer(dados[self.inicio[s]: self.inicio[s] + self.passos[s] * self.n], dtype=np.uint8).reshape(self.n, self.passos[s])
            col = bruto[:, off: off + TAM[fmt] * d].copy()
            self.attr[i] = col.view(DT[fmt]).reshape(self.n, d)
        fi = int(re.search(r"\n  m_IndexFormat: (\d+)", t).group(1))
        mi = re.search(r"\n  m_IndexBuffer: ([0-9a-fA-F]*)", t)
        self.indices = np.frombuffer(bytes.fromhex(mi.group(1)), dtype=np.uint16 if fi == 0 else np.uint32).astype(np.int64)
        self.num_sub = len(re.findall(r"\n  - serializedVersion: 2\n    firstByte: ", t))

    def gravar(self, novos_attr, tris):
        n = len(novos_attr[POS])
        partes, pos = [], 0
        for s in sorted(self.passos):
            alin = (pos + 15) // 16 * 16
            partes.append(b"\x00" * (alin - pos))
            pos = alin
            bloco = np.zeros((n, self.passos[s]), dtype=np.uint8)
            for i, (st, off, fmt, dim) in enumerate(self.canais):
                d = dim & 0xF
                if st != s or not d:
                    continue
                col = np.ascontiguousarray(novos_attr[i].astype(DT[fmt]).reshape(n, d)).view(np.uint8).reshape(n, -1)
                bloco[:, off: off + TAM[fmt] * d] = col
            partes.append(bloco.tobytes())
            pos += bloco.nbytes
        dados = b"".join(partes)
        idx16 = n < 65535
        ib = tris.astype(np.uint16 if idx16 else np.uint32).ravel().tobytes()
        t = self.t
        t = re.sub(r"(\n    m_VertexCount: )\d+", lambda m: m.group(1) + str(n), t, count=1)
        t = re.sub(r"(\n    m_DataSize: )\d+", lambda m: m.group(1) + str(len(dados)), t, count=1)
        t = re.sub(r"(\n    _typelessdata: )[0-9a-fA-F]*", lambda m: m.group(1) + dados.hex(), t, count=1)
        t = re.sub(r"(\n  m_IndexFormat: )\d+", lambda m: m.group(1) + ("0" if idx16 else "1"), t, count=1)
        t = re.sub(r"(\n  m_IndexBuffer: )[0-9a-fA-F]*", lambda m: m.group(1) + ib.hex(), t, count=1)
        p = novos_attr[POS].astype(np.float64)
        c, e = (p.min(0) + p.max(0)) / 2, (p.max(0) - p.min(0)) / 2
        fv = lambda v: "{x: %s, y: %s, z: %s}" % tuple(repr(float(np.float32(a))) for a in v)
        t = re.sub(r"(\n    firstByte: )\d+(\n    indexCount: )\d+(\n    topology: 0\n    baseVertex: 0\n    firstVertex: )\d+(\n    vertexCount: )\d+(\n    localAABB:\n      m_Center: )\{[^}]*\}(\n      m_Extent: )\{[^}]*\}",
                   lambda m: m.group(1) + "0" + m.group(2) + str(tris.size) + m.group(3) + "0" + m.group(4) + str(n) + m.group(5) + fv(c) + m.group(6) + fv(e), t, count=1)
        t = re.sub(r"(\n  m_LocalAABB:\n    m_Center: )\{[^}]*\}(\n    m_Extent: )\{[^}]*\}", lambda m: m.group(1) + fv(c) + m.group(2) + fv(e), t, count=1)
        # caixas por osso (m_BonesAABB), se houver
        mb = re.search(r"\n  m_BonesAABB:\n((?:  - m_Min: \{[^}]*\}\n    m_Max: \{[^}]*\}\n)+)", t)
        if mb and PESO in novos_attr:
            nb = len(re.findall(r"m_Min:", mb.group(1)))
            w, b = novos_attr[PESO], novos_attr[OSSO].astype(np.int64)
            linhas = []
            for k in range(nb):
                sel = np.any((b == k) & (w > 0), axis=1)
                if sel.any():
                    mn, mx = p[sel].min(0), p[sel].max(0)
                else:
                    mn, mx = np.array([np.inf] * 3), np.array([-np.inf] * 3)
                fi_ = lambda v: "{x: %s, y: %s, z: %s}" % tuple(("Infinity" if a == np.inf else "-Infinity" if a == -np.inf else repr(float(np.float32(a)))) for a in v)
                linhas.append("  - m_Min: %s\n    m_Max: %s\n" % (fi_(mn), fi_(mx)))
            t = t[: mb.start(1)] + "".join(linhas) + t[mb.end(1):]
        open(self.caminho, "w", encoding="utf-8", newline="\n").write(t)


def alinhar(origem, alvo):
    arv = cKDTree(alvo)
    rng = np.random.default_rng(1)
    amostra = origem[rng.choice(len(origem), min(4000, len(origem)), replace=False)]
    co, ca = (origem.min(0) + origem.max(0)) / 2, (alvo.min(0) + alvo.max(0)) / 2
    melhor = None
    for perm in itertools.permutations(range(3)):
        for sinais in itertools.product((1, -1), repeat=3):
            M = np.zeros((3, 3))
            for i in range(3):
                M[i, perm[i]] = sinais[i]
            o = (origem - co) @ M.T
            esc = np.linalg.norm(alvo.max(0) - alvo.min(0)) / max(np.linalg.norm(o.max(0) - o.min(0)), 1e-9)
            T = ca - esc * (co @ M.T)
            d, _ = arv.query(esc * (amostra @ M.T) + T)
            if melhor is None or np.median(d) < melhor[0]:
                melhor = (float(np.median(d)), M, esc, T)
    _, M, esc, T = melhor
    A = esc * M
    for _ in range(25):
        p = amostra @ A.T + T
        d, j = arv.query(p)
        ok = d <= np.percentile(d, 90)
        X, Y = amostra[ok], alvo[j[ok]]
        mx, my = X.mean(0), Y.mean(0)
        U, S, Vt = np.linalg.svd((Y - my).T @ (X - mx) / len(X))
        D = np.eye(3)
        if np.linalg.det(U @ Vt) * np.linalg.det(M) < 0:
            D[2, 2] = -1
        R = U @ D @ Vt
        s = np.trace(np.diag(S) @ D) / ((X - mx) ** 2).sum(1).mean()
        A, T = s * R, my - s * R @ mx
    d, _ = arv.query(amostra @ A.T + T)
    return A, T, d


def tangentes(pos, nor, uv, tris):
    t1 = np.zeros_like(pos)
    t2 = np.zeros_like(pos)
    a, b, c = tris[:, 0], tris[:, 1], tris[:, 2]
    e1, e2 = pos[b] - pos[a], pos[c] - pos[a]
    d1, d2 = uv[b] - uv[a], uv[c] - uv[a]
    r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    r = np.where(np.abs(r) < 1e-12, 1e-12, r)
    sd = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / r[:, None]
    td = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) / r[:, None]
    for k in (a, b, c):
        np.add.at(t1, k, sd)
        np.add.at(t2, k, td)
    t = t1 - nor * np.einsum("ij,ij->i", nor, t1)[:, None]
    ln = np.linalg.norm(t, axis=1, keepdims=True)
    t = np.where(ln > 1e-12, t / np.maximum(ln, 1e-12), np.array([1.0, 0, 0]))
    w = np.where(np.einsum("ij,ij->i", np.cross(nor, t), t2) < 0, -1.0, 1.0)
    return np.hstack([t, w[:, None]])


def ler_obj_objetos(caminho):
    """OBJ com várias peças ('o Nome'): arrays globais + faces por objeto."""
    v, vt, vn, objs, atual = [], [], [], {}, None
    for linha in open(caminho, encoding="utf-8", errors="replace"):
        if linha.startswith("o "):
            atual = linha[2:].strip()
            objs[atual] = []
        elif linha.startswith("v "):
            v.append([float(x) for x in linha.split()[1:4]])
        elif linha.startswith("vt "):
            vt.append([float(x) for x in linha.split()[1:3]])
        elif linha.startswith("vn "):
            vn.append([float(x) for x in linha.split()[1:4]])
        elif linha.startswith("f "):
            cantos = []
            for c in linha.split()[1:]:
                p = c.split("/")
                cantos.append((int(p[0]) - 1, int(p[1]) - 1 if len(p) > 1 and p[1] else -1, int(p[2]) - 1 if len(p) > 2 and p[2] else -1))
            objs[atual].append(cantos)
    return np.array(v), (np.array(vt) if vt else None), (np.array(vn) if vn else None), objs


def processar(nome, pos, uv, nor, tris, A, T, gravar):
    """Monta e (opcionalmente) grava a peça já subdividida 'nome' (asset do Unity) com o alinhamento A,T."""
    caminho0 = PROJETOS[0][0] + REL_PASTA + nome + ".asset"
    original = open(caminho0, "rb").read()
    m = Malha(caminho0)
    assert m.num_sub == 1, nome + ": mais de uma submalha"
    pos = pos @ A.T + T
    R = A / np.cbrt(abs(np.linalg.det(A)))
    nor = (nor if nor is not None else np.zeros_like(pos)) @ R.T
    nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-12)
    if np.linalg.det(A) < 0:
        tris = tris[:, [0, 2, 1]]
    pos_u = m.attr[POS].astype(np.float64)
    arv = cKDTree(pos_u)
    d1, j1 = arv.query(pos)
    print("%s: Unity %d v/%d tri -> %d v/%d tri; distância da peça nova à antiga: mediana %.2f mm, p95 %.2f mm"
          % (nome, m.n, len(m.indices) // 3, len(pos), len(tris), np.median(d1) * 1000, np.percentile(d1, 95) * 1000))
    if np.median(d1) > 0.01:
        print("  PEÇA NÃO CASA COM O ASSET (>10 mm) — pulada")
        return
    if UV0 in m.attr:
        uv_u = m.attr[UV0].astype(np.float64)
        perto = d1 < np.percentile(d1, 30)
        uv_inv = uv.copy(); uv_inv[:, 1] = 1 - uv_inv[:, 1]
        e_d = np.median(np.abs(uv[perto] - uv_u[j1[perto]]))
        e_i = np.median(np.abs(uv_inv[perto] - uv_u[j1[perto]]))
        if e_i < e_d:
            uv = uv_inv
    novos = {POS: pos, NOR: nor, UV0: uv}
    if TAN in m.attr:
        novos[TAN] = tangentes(pos, nor, uv, tris)
    if PESO in m.attr and OSSO in m.attr:
        d, j = arv.query(pos, k=min(4, m.n))
        w = 1.0 / np.maximum(d, 1e-6) ** 2
        w /= w.sum(1, keepdims=True)
        nb = int(m.attr[OSSO].max()) + 1
        acum = np.zeros((len(pos), nb))
        for k in range(j.shape[1]):
            ow, ob = m.attr[PESO][j[:, k]].astype(np.float64), m.attr[OSSO][j[:, k]].astype(np.int64)
            for c in range(ow.shape[1]):
                np.add.at(acum, (np.arange(len(pos)), ob[:, c]), ow[:, c] * w[:, k])
        dw, di = m.attr[PESO].shape[1], m.attr[OSSO].shape[1]
        kk = max(dw, di)
        ordem = np.argsort(-acum, axis=1)
        top = ordem[:, :kk] if ordem.shape[1] >= kk else np.hstack([ordem, np.zeros((len(pos), kk - ordem.shape[1]), dtype=ordem.dtype)])
        tw = np.take_along_axis(np.hstack([acum, np.zeros((len(pos), max(0, kk - nb)))]), top, 1)
        tw[:, dw:] = 0
        tw /= np.maximum(tw.sum(1, keepdims=True), 1e-12)
        novos[PESO], novos[OSSO] = tw[:, :dw], top[:, :di]
    for i in m.attr:
        if i not in novos:
            novos[i] = m.attr[i][j1]
    if not gravar:
        return
    for proj, bkp in PROJETOS:
        alvo = proj + REL_PASTA + nome + ".asset"
        if open(alvo, "rb").read() != original:
            print("  PULADO (difere do original do web): " + alvo)
            continue
        dbk = bkp + REL_PASTA + nome + ".asset"
        os.makedirs(os.path.dirname(dbk), exist_ok=True)
        if not os.path.exists(dbk):
            shutil.copy2(alvo, dbk)
        mm = Malha(alvo)
        mm.gravar(novos, tris)
        chk = Malha(alvo)
        assert chk.n == len(pos) and np.allclose(chk.attr[POS], pos.astype(np.float32))
        print("  gravado: " + alvo)


def main_multi():
    """--multi BASE.obj SUB.obj [--gravar]: todas as peças do OBJ subdividido; alinhamento pelas que têm base."""
    base_obj, sub_obj = sys.argv[2], sys.argv[3]
    gravar = "--gravar" in sys.argv
    vb, _, _, ob = ler_obj_objetos(PASTA_OBJ + base_obj)
    vs, vts, vns, os_ = ler_obj_objetos(PASTA_OBJ + sub_obj)
    A = T = None
    for nome_b, faces in ob.items():
        asset = nome_b[:-2] if nome_b.endswith("_M") else nome_b
        if not os.path.exists(PROJETOS[0][0] + REL_PASTA + asset + ".asset"):
            continue
        idx = np.unique([c[0] for f in faces for c in f])
        m = Malha(PROJETOS[0][0] + REL_PASTA + asset + ".asset")
        A_, T_, d = alinhar(vb[idx], m.attr[POS].astype(np.float64))
        print("alinhamento por %s: escala %.5f, mediana %.3f mm" % (asset, np.cbrt(abs(np.linalg.det(A_))), np.median(d) * 1000))
        if np.median(d) < 0.0005:
            A, T = A_, T_
            break
    if A is None:
        print("sem alinhamento confiável — nada feito")
        return 1
    for nome_s, faces in os_.items():
        asset = nome_s[:-2] if nome_s.endswith("_M") else nome_s
        if not os.path.exists(PROJETOS[0][0] + REL_PASTA + asset + ".asset"):
            print("%s: sem asset no Unity — pulada" % asset)
            continue
        pos, uv, nor, tris = vertices_unity(vs, vts, vns, faces)
        processar(asset, pos, uv, nor, tris, A, T, gravar)
    if not gravar:
        print("(simulação: nada gravado; use --gravar)")
    return 0


def main():
    if len(sys.argv) > 1 and sys.argv[1] == "--multi":
        return main_multi()
    if len(sys.argv) < 4:
        print(__doc__ or "uso: base.obj sub.obj NomeAsset [--gravar]")
        return 2
    base_obj, sub_obj, nome = sys.argv[1], sys.argv[2], sys.argv[3]
    gravar = "--gravar" in sys.argv
    caminho0 = PROJETOS[0][0] + REL_PASTA + nome + ".asset"
    original = open(caminho0, "rb").read()
    m = Malha(caminho0)
    assert m.num_sub == 1, "peça com mais de uma submalha: não suportado"
    vb, _, _, _ = ler_obj(PASTA_OBJ + base_obj)
    v, vt, vn, faces = ler_obj(PASTA_OBJ + sub_obj)
    pos_u = m.attr[POS].astype(np.float64)
    A, T, dist = alinhar(vb, pos_u)
    print("%s: Unity %d vértices / %d tri; BASE %d; alinhamento: escala %.5f, mediana %.3f mm, p95 %.3f mm"
          % (nome, m.n, len(m.indices) // 3, len(vb), np.cbrt(abs(np.linalg.det(A))), np.median(dist) * 1000, np.percentile(dist, 95) * 1000))
    if np.median(dist) > 0.002:
        print("ALINHAMENTO RUIM — não gravo")
        return 1
    pos, uv, nor, tris = vertices_unity(v, vt, vn, faces)
    pos = pos @ A.T + T
    R = A / np.cbrt(abs(np.linalg.det(A)))
    if nor is None:
        nor = np.zeros_like(pos)
    nor = nor @ R.T
    nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-12)
    if np.linalg.det(A) < 0:          # espelhamento troca a orientação dos triângulos
        tris = tris[:, [0, 2, 1]]
    # UV: o Unity pode ter V invertido em relação ao OBJ — escolhe o que casa com a malha atual
    arv = cKDTree(pos_u)
    d1, j1 = arv.query(pos)
    if UV0 in m.attr:
        uv_u = m.attr[UV0].astype(np.float64)
        perto = d1 < 1e-4
        e_igual = np.median(np.abs(uv[perto] - uv_u[j1[perto]])) if perto.any() else 0
        uv_inv = uv.copy(); uv_inv[:, 1] = 1 - uv_inv[:, 1]
        e_inv = np.median(np.abs(uv_inv[perto] - uv_u[j1[perto]])) if perto.any() else 1
        if e_inv < e_igual:
            uv = uv_inv
        print("UV: erro %.4f (direto) / %.4f (V invertido) -> usando %s" % (e_igual, e_inv, "invertido" if e_inv < e_igual else "direto"))
    novos = {POS: pos, NOR: nor, UV0: uv}
    if TAN in m.attr:
        novos[TAN] = tangentes(pos, nor, uv, tris)
    if PESO in m.attr and OSSO in m.attr:
        d, j = arv.query(pos, k=min(4, m.n))
        w = 1.0 / np.maximum(d, 1e-6) ** 2
        w /= w.sum(1, keepdims=True)
        nb = int(m.attr[OSSO].max()) + 1
        acum = np.zeros((len(pos), nb))
        for k in range(j.shape[1]):
            ow, ob = m.attr[PESO][j[:, k]].astype(np.float64), m.attr[OSSO][j[:, k]].astype(np.int64)
            for c in range(ow.shape[1]):
                np.add.at(acum, (np.arange(len(pos)), ob[:, c]), ow[:, c] * w[:, k])
        dw, di = m.attr[PESO].shape[1], m.attr[OSSO].shape[1]
        k = max(dw, di)
        ordem = np.argsort(-acum, axis=1)
        top = ordem[:, :k] if ordem.shape[1] >= k else np.hstack([ordem, np.zeros((len(pos), k - ordem.shape[1]), dtype=ordem.dtype)])
        tw = np.take_along_axis(np.hstack([acum, np.zeros((len(pos), max(0, k - nb)))]), top, 1)
        tw[:, dw:] = 0
        tw /= np.maximum(tw.sum(1, keepdims=True), 1e-12)
        novos[PESO], novos[OSSO] = tw[:, :dw], top[:, :di]
        print("canais de pesos/ossos: %d/%d colunas" % (dw, di))
        print("pesos: %d ossos; soma mín %.4f" % (nb, tw.sum(1).min()))
    for i in m.attr:
        if i not in novos:
            novos[i] = m.attr[i][j1]
    print("novo: %d vértices / %d triângulos (era %d / %d)" % (len(pos), len(tris), m.n, len(m.indices) // 3))
    if not gravar:
        print("(simulação: nada gravado; use --gravar)")
        return 0
    for proj, bkp in PROJETOS:
        alvo = proj + REL_PASTA + nome + ".asset"
        if open(alvo, "rb").read() != original:
            print("PULADO (difere do original do web): " + alvo)
            continue
        dbk = bkp + REL_PASTA + nome + ".asset"
        os.makedirs(os.path.dirname(dbk), exist_ok=True)
        if not os.path.exists(dbk):
            shutil.copy2(alvo, dbk)
        mm = Malha(alvo)
        mm.gravar(novos, tris)
        chk = Malha(alvo)
        assert chk.n == len(pos) and np.allclose(chk.attr[POS], pos.astype(np.float32))
        print("gravado: %s (backup: %s)" % (alvo, dbk))
    return 0


if __name__ == "__main__":
    sys.exit(main())
