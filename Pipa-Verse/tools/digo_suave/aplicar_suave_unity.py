# 02/12/2026 — Leva a suavização da cabeça do Digo (feita à mão no Blender, pincel Smooth) para a malha do Unity.
#
# Entrada: Digo_cabeca_ORIGINAL.obj e Digo_cabeca_SUAVE.obj (mesma malha do Blender, antes/depois; exportados pelo menu
# File > Export > Wavefront, sem modificadores). Saída: a MESMA Digo2_cabeca.asset do Unity (mesmo GUID/fileID, prefab
# intacto) com as posições e normais da pele deslocadas. UV, pesos, ossos, bindposes e formas dos olhos não mudam.
#
# A cabeça do Unity é outra versão (88 mil triângulos contra 98,7 mil no Blender), então o deslocamento de cada vértice
# do Unity vem dos vizinhos mais próximos no OBJ original (média ponderada pela distância), depois de alinhar os dois
# espaços (eixos/escala/translação acham-se sozinhos e são refinados por ICP). Olhos (submalhas 2 e 3) ficam fixos.
#
# Uso:  python -I aplicar_suave_unity.py            -> só mede e mostra (não grava)
#       python -I aplicar_suave_unity.py --gravar   -> grava nos dois projetos (com backup antes)
import os, re, sys, shutil, itertools
import numpy as np
from scipy.spatial import cKDTree

RAIZ = r"\\DESKTOP-NSEI3JI\Pipa Verse"
PASTA_OBJ = os.path.join(RAIZ, r"Pipa-Verse\Avatar\Digo_suave_2026-12-02")
REL_ASSET = r"Assets\PipaVerse\Personagens\digo_genies2\Malhas\Digo2_cabeca.asset"
PROJETOS = [
    (os.path.join(RAIZ, "PipaVerse-Web"), os.path.join(RAIZ, r"PipaVerse-Web\_X_backup\antes_correcoes_2026-12-01")),
    (os.path.join(RAIZ, r"Pipa-Verse\PipaVerse-Unity63"), os.path.join(RAIZ, r"Pipa-Verse\PipaVerse-Unity63\Backups\antes_correcoes_2026-12-01")),
]
SUBMALHAS_FIXAS = {2, 3}   # olhos
TAM_FORMATO = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}


def ler_obj(caminho):
    v = []
    with open(caminho, encoding="utf-8", errors="replace") as f:
        for linha in f:
            if linha.startswith("v "):
                p = linha.split()
                v.append((float(p[1]), float(p[2]), float(p[3])))
    return np.array(v, dtype=np.float64)


class MalhaUnity:
    def __init__(self, caminho):
        self.caminho = caminho
        self.texto = open(caminho, encoding="utf-8").read()
        t = self.texto
        self.n = int(re.search(r"\n    m_VertexCount: (\d+)", t).group(1))
        bloco = re.search(r"\n    m_Channels:\n((?:    - stream: \d+\n      offset: \d+\n      format: \d+\n      dimension: \d+\n)+)", t).group(1)
        self.canais = [tuple(int(x) for x in m) for m in re.findall(r"stream: (\d+)\n      offset: (\d+)\n      format: (\d+)\n      dimension: (\d+)", bloco)]
        self.tam_dados = int(re.search(r"\n    m_DataSize: (\d+)", t).group(1))
        m = re.search(r"\n    _typelessdata: ([0-9a-fA-F]+)", t)
        self.hex_ini, self.hex_fim = m.start(1), m.end(1)
        self.dados = bytearray(bytes.fromhex(m.group(1)))
        assert len(self.dados) == self.tam_dados, (len(self.dados), self.tam_dados)
        # passos e inícios de cada fluxo (Unity alinha cada fluxo em 16 bytes)
        passos = {}
        for s, off, fmt, dim in self.canais:
            if dim:
                passos[s] = max(passos.get(s, 0), off + TAM_FORMATO[fmt] * (dim & 0xF))
        self.passos, self.inicio, pos = passos, {}, 0
        for s in sorted(passos):
            pos = (pos + 15) // 16 * 16
            self.inicio[s] = pos
            pos += passos[s] * self.n
        assert pos == self.tam_dados, ("layout inesperado", pos, self.tam_dados, passos)
        assert self.canais[0][:3] == (0, 0, 0) and self.canais[0][3] == 3, "posição não é float3 no fluxo 0"
        assert self.canais[1][:3] == (0, 12, 0) and self.canais[1][3] == 3, "normal não é float3 no fluxo 0 offset 12"
        p0 = self.passos[0]
        bruto = np.frombuffer(bytes(self.dados[self.inicio[0]: self.inicio[0] + p0 * self.n]), dtype=np.float32).reshape(self.n, p0 // 4)
        self.pos = bruto[:, 0:3].astype(np.float64)
        self.nor = bruto[:, 3:6].astype(np.float64)
        # índices
        self.fmt_idx = int(re.search(r"\n  m_IndexFormat: (\d+)", t).group(1))
        mi = re.search(r"\n  m_IndexBuffer: ([0-9a-fA-F]+)", t)
        tipo = np.uint16 if self.fmt_idx == 0 else np.uint32
        self.indices = np.frombuffer(bytes.fromhex(mi.group(1)), dtype=tipo).astype(np.int64)
        self.submalhas = [(int(a), int(b)) for a, b in re.findall(r"\n  - serializedVersion: 2\n    firstByte: (\d+)\n    indexCount: (\d+)", t)]
        tb = 2 if self.fmt_idx == 0 else 4
        self.tris_por_sub = [self.indices[fb // tb: fb // tb + ic].reshape(-1, 3) for fb, ic in self.submalhas]

    def gravar(self, novas_pos, novas_nor):
        p0 = self.passos[0]
        bruto = np.frombuffer(bytes(self.dados[self.inicio[0]: self.inicio[0] + p0 * self.n]), dtype=np.float32).reshape(self.n, p0 // 4).copy()
        bruto[:, 0:3] = novas_pos.astype(np.float32)
        bruto[:, 3:6] = novas_nor.astype(np.float32)
        self.dados[self.inicio[0]: self.inicio[0] + p0 * self.n] = bruto.tobytes()
        hexa = self.dados.hex()
        t = self.texto[: self.hex_ini] + hexa + self.texto[self.hex_fim:]
        # caixas (AABB) da malha e das submalhas que mudaram
        def caixa(vs):
            mn, mx = vs.min(0), vs.max(0)
            c, e = (mn + mx) / 2, (mx - mn) / 2
            return c, e
        def fmt(v):
            return "{x: %s, y: %s, z: %s}" % tuple(repr(float(np.float32(a))) for a in v)
        c, e = caixa(novas_pos)
        t = re.sub(r"(\n  m_LocalAABB:\n    m_Center: )\{[^}]*\}(\n    m_Extent: )\{[^}]*\}", lambda m: m.group(1) + fmt(c) + m.group(2) + fmt(e), t, count=1)
        partes = t.split("\n  - serializedVersion: 2\n    firstByte: ")
        for i, tris in enumerate(self.tris_por_sub):
            if i in SUBMALHAS_FIXAS:
                continue
            c, e = caixa(novas_pos[np.unique(tris)])
            partes[i + 1] = re.sub(r"(localAABB:\n      m_Center: )\{[^}]*\}(\n      m_Extent: )\{[^}]*\}", lambda m: m.group(1) + fmt(c) + m.group(2) + fmt(e), partes[i + 1], count=1)
        t = "\n  - serializedVersion: 2\n    firstByte: ".join(partes)
        open(self.caminho, "w", encoding="utf-8", newline="\n").write(t)


def normais_suaves(pos, tris):
    """Normais por posição soldada (costuras de UV não quebram o sombreamento), ponderadas pela área."""
    chave = np.round(pos, 6)
    _, grupo = np.unique(chave, axis=0, return_inverse=True)
    grupo = grupo.ravel()
    a, b, c = pos[tris[:, 0]], pos[tris[:, 1]], pos[tris[:, 2]]
    fn = np.cross(b - a, c - a)
    acum = np.zeros((grupo.max() + 1, 3))
    for k in range(3):
        np.add.at(acum, grupo[tris[:, k]], fn)
    n = acum[grupo]
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def dobras(pos, tris, limite_graus):
    """Fração das arestas internas cujas faces dobram mais que limite_graus (medida de 'serrilhado')."""
    chave = np.round(pos, 6)
    _, g = np.unique(chave, axis=0, return_inverse=True)
    g = g.ravel()
    t = g[tris]
    fn = np.cross(pos[tris[:, 1]] - pos[tris[:, 0]], pos[tris[:, 2]] - pos[tris[:, 0]])
    fn /= np.maximum(np.linalg.norm(fn, axis=1, keepdims=True), 1e-12)
    arestas = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]])
    faces = np.tile(np.arange(len(t)), 3)
    arestas.sort(axis=1)
    ordem = np.lexsort((arestas[:, 1], arestas[:, 0]))
    a, f = arestas[ordem], faces[ordem]
    iguais = np.all(a[1:] == a[:-1], axis=1)
    i = np.nonzero(iguais)[0]
    cos = np.einsum("ij,ij->i", fn[f[i]], fn[f[i + 1]])
    return float(np.mean(cos < np.cos(np.radians(limite_graus))))


def alinhar(origem, alvo):
    """Acha M (eixos com sinal), escala e translação levando origem -> alvo; refina com ICP (similaridade)."""
    arv = cKDTree(alvo)
    rng = np.random.default_rng(1)
    amostra = origem[rng.choice(len(origem), min(4000, len(origem)), replace=False)]
    ce_o, ce_a = (origem.min(0) + origem.max(0)) / 2, (alvo.min(0) + alvo.max(0)) / 2
    melhor = None
    for perm in itertools.permutations(range(3)):
        for sinais in itertools.product((1, -1), repeat=3):
            M = np.zeros((3, 3))
            for i in range(3):
                M[i, perm[i]] = sinais[i]
            o = (origem - ce_o) @ M.T
            esc = np.linalg.norm(alvo.max(0) - alvo.min(0)) / np.linalg.norm(o.max(0) - o.min(0))
            T = ce_a - esc * (ce_o @ M.T)
            d, _ = arv.query(esc * (amostra @ M.T) + T)
            med = float(np.median(d))
            if melhor is None or med < melhor[0]:
                melhor = (med, M, esc, T)
    _, M, esc, T = melhor
    A = esc * M
    for _ in range(25):   # ICP: casa cada ponto da amostra ao mais próximo e resolve a similaridade (Umeyama)
        p = amostra @ A.T + T
        d, j = arv.query(p)
        ok = d < np.percentile(d, 90)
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


def main():
    gravar = "--gravar" in sys.argv
    orig = ler_obj(os.path.join(PASTA_OBJ, "Digo_cabeca_ORIGINAL.obj"))
    suave = ler_obj(os.path.join(PASTA_OBJ, "Digo_cabeca_SUAVE.obj"))
    assert orig.shape == suave.shape, ("OBJs com contagens diferentes", orig.shape, suave.shape)
    desl_obj = suave - orig
    print("OBJ: %d vértices; deslocados >0,1 mm: %d; máx %.2f mm" % (len(orig), int((np.linalg.norm(desl_obj, axis=1) > 1e-4).sum()), np.linalg.norm(desl_obj, axis=1).max() * 1000))

    caminho0 = os.path.join(PROJETOS[0][0], REL_ASSET)
    original_bytes = open(caminho0, "rb").read()
    m = MalhaUnity(caminho0)
    fixos = set()
    for i in SUBMALHAS_FIXAS:
        fixos |= set(np.unique(m.tris_por_sub[i]).tolist())
    moveis = np.array(sorted(set(range(m.n)) - fixos))
    print("Unity: %d vértices, %d submalhas, %d móveis (olhos fixos: %d)" % (m.n, len(m.submalhas), len(moveis), len(fixos)))

    A, T, dist = alinhar(orig, m.pos[moveis])
    print("alinhamento OBJ->Unity: escala %.5f; distância ao vizinho: mediana %.3f mm, p95 %.3f mm" % (np.cbrt(abs(np.linalg.det(A))), np.median(dist) * 1000, np.percentile(dist, 95) * 1000))
    if np.median(dist) > 0.002:
        print("ALINHAMENTO RUIM — não gravo nada")
        return 1

    orig_u = orig @ A.T + T
    desl_u = desl_obj @ A.T
    arv = cKDTree(orig_u)
    d, j = arv.query(m.pos[moveis], k=4)
    w = 1.0 / np.maximum(d, 1e-5) ** 2
    w /= w.sum(1, keepdims=True)
    desl = (desl_u[j] * w[:, :, None]).sum(1)
    longe = d[:, 0] > 0.004          # sem correspondência no Blender (>4 mm): não mexe
    desl[longe] = 0
    novas = m.pos.copy()
    novas[moveis] += desl
    print("vértices do Unity deslocados >0,1 mm: %d; máx %.2f mm; sem par (>4 mm): %d" % (int((np.linalg.norm(desl, axis=1) > 1e-4).sum()), np.linalg.norm(desl, axis=1).max() * 1000, int(longe.sum())))

    todas = np.concatenate(m.tris_por_sub)
    n_antes, n_depois = normais_suaves(m.pos, todas), normais_suaves(novas, todas)
    novas_nor = m.nor.copy()
    novas_nor[moveis] = m.nor[moveis] - n_antes[moveis] + n_depois[moveis]
    novas_nor[moveis] /= np.maximum(np.linalg.norm(novas_nor[moveis], axis=1, keepdims=True), 1e-12)
    pele = m.tris_por_sub[0]
    print("pele: arestas dobrando >30°: %.1f%% -> %.1f%%; >60°: %.1f%% -> %.1f%%" % (100 * dobras(m.pos, pele, 30), 100 * dobras(novas, pele, 30), 100 * dobras(m.pos, pele, 60), 100 * dobras(novas, pele, 60)))

    if not gravar:
        print("(simulação: nada gravado; rode com --gravar)")
        return 0
    for proj, bkp in PROJETOS:
        alvo = os.path.join(proj, REL_ASSET)
        if open(alvo, "rb").read() != original_bytes:
            print("PULADO (difere do web, não sobrescrevo): " + alvo)
            continue
        destino_bkp = os.path.join(bkp, REL_ASSET)
        os.makedirs(os.path.dirname(destino_bkp), exist_ok=True)
        if not os.path.exists(destino_bkp):
            shutil.copy2(alvo, destino_bkp)
        mm = MalhaUnity(alvo)
        mm.gravar(novas, novas_nor)
        chk = MalhaUnity(alvo)
        assert np.allclose(chk.pos, novas, atol=1e-6) and chk.n == m.n
        print("gravado: %s (backup em %s)" % (alvo, destino_bkp))
    return 0


if __name__ == "__main__":
    sys.exit(main())
