# 20/10/2026 — avatar do jogador (catálogo próprio, exportado do Unity por tools/barbearia/unity/exportar_avatar_jogador.cs)
# posto na pose sentada APROVADA (Resources/pose_cadeira_sentado.json) exatamente como a PoseCalculadaGenies faz no jogo:
# rotação de mundo dos 22 ossos = D * repouso, quadril na posição gravada, demais ossos pelos locais de repouso; pele = soma
# dos pesos (osso_mundo * bindpose). Tudo no referencial do ponto "cena" da cadeira, eixos do Unity (x dir, y cima, z frente).
# Só numpy: roda no Blender e fora dele (mesmo cálculo, para conferir).
import json, os, numpy as np

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
DADOS = os.path.join(RAIZ, r"tools\barbearia\dados")
POSE = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Resources\pose_cadeira_sentado.json")


def q2m(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def qslerp(a, b, t):
    a = np.array(a, float); b = np.array(b, float); d = float(np.dot(a, b))
    if d < 0: b = -b; d = -d
    if d > 0.9995: r = a + (b - a) * t; return tuple(r / np.linalg.norm(r))
    th = np.arccos(d); s = np.sin(th)
    return tuple((np.sin((1 - t) * th) * a + np.sin(t * th) * b) / s)


class Avatar:
    def __init__(self, nome="avatar_jogador"):
        d = json.load(open(os.path.join(DADOS, nome + ".json"), encoding="utf-8"))
        raw = open(os.path.join(DADOS, nome + ".bin"), "rb").read()
        self.ossos = d["ossos"]; self.n = len(self.ossos)
        self.nomes = [o["n"] for o in self.ossos]
        self.idx = {n: i for i, n in enumerate(self.nomes)}
        self.repouso = {int(k): tuple(v) for k, v in d["repouso"].items()}
        self.info = d
        self.malhas = []
        for m in d["malhas"]:
            if m["papel"] == "?": continue                     # mochila: some quando senta (JogoCenasLoja)
            o = m["off"]; nv, nt = m["nv"], m["nt"]
            V = np.frombuffer(raw, np.float32, nv * 3, o).reshape(nv, 3).astype(float); o += nv * 12
            T = np.frombuffer(raw, np.int32, nt, o).reshape(-1, 3).copy(); o += nt * 4
            BI = np.frombuffer(raw, np.int32, nv * 8, o).reshape(nv, 8); o += nv * 32
            W = BI[:, 4:].view(np.float32).astype(float); BI = BI[:, :4].copy()
            tem = int(np.frombuffer(raw, np.int32, 1, o)[0]); o += 4
            UV = np.frombuffer(raw, np.float32, nv * 2, o).reshape(nv, 2).copy() if tem else None
            bind = np.array(m["bind"], float).reshape(-1, 4, 4).transpose(0, 2, 1)   # colunas -> linhas
            s2r = np.array(m["s2r"], float).reshape(4, 4).T
            self.malhas.append(dict(nome=m["n"], papel=m["papel"], mat=m["mat"], cor=m["cor"], V=V, T=T, BI=BI, W=W, UV=UV,
                                    bind=bind, ossos=np.array(m["ossos"]), s2r=s2r))
        P = json.load(open(POSE))
        self.pq = P["quadros"]; self.pn = P["ossos"]
        self.prot = np.array(P["rot"], float).reshape(self.pq, len(self.pn), 4)
        self.pquad = np.array(P["quadril"], float).reshape(self.pq, 3)

    def mundo(self, q):
        """Matrizes 4x4 de cada osso no quadro q (contínuo) da pose sentada."""
        a = int(np.floor(q)) % self.pq; b = (a + 1) % self.pq; w = q - np.floor(q)
        alvo = {}
        for i, n in enumerate(self.pn):
            j = self.idx.get(n)
            if j is None or j not in self.repouso: continue
            D = qslerp(self.prot[a, i], self.prot[b, i], w)
            alvo[j] = qmul(D, self.repouso[j])
        quad = self.pquad[a] * (1 - w) + self.pquad[b] * w
        M = [None] * self.n
        for j, o in enumerate(self.ossos):
            p = o["p"]
            lp = np.array(o["lp"]); ls = np.array(o["ls"])
            lr = o["lr"] if o["h"] else o["la"]
            if p < 0:
                M[j] = np.eye(4); continue
            P_ = M[p]
            pos = P_[:3, :3] @ lp + P_[:3, 3]
            if j in alvo:
                R = q2m(alvo[j])
                if self.nomes[j] == "Hips": pos = quad
            else:
                Rp = P_[:3, :3] / np.linalg.norm(P_[:3, :3], axis=0)     # rotação do pai sem escala
                R = Rp @ q2m(lr)
            Mj = np.eye(4); Mj[:3, :3] = R * ls; Mj[:3, 3] = pos
            if j not in alvo:
                Mj[:3, :3] = P_[:3, :3] @ (q2m(lr) * ls)                  # filho herda escala do pai (como o Unity, sem cisalhamento)
            M[j] = Mj
        return M

    def pele(self, q):
        """Vértices de cada malha no quadro q (referencial da cena, eixos do Unity)."""
        M = self.mundo(q); out = []
        for m in self.malhas:
            S = np.stack([M[o] if o >= 0 else np.eye(4) for o in m["ossos"]]) @ m["bind"]   # (nb,4,4)
            Vh = np.c_[m["V"], np.ones(len(m["V"]))]
            acc = np.zeros((len(Vh), 3))
            for k in range(4):
                Sk = S[m["BI"][:, k]]
                acc += m["W"][:, k:k + 1] * np.einsum("nij,nj->ni", Sk, Vh)[:, :3]
            out.append(acc)
        return out


def u2b(P):
    """Unity (x dir, y cima, z frente) -> Blender no referencial da cena (igual a M do exportar_barbearia_unity)."""
    P = np.asarray(P); return np.c_[-P[..., 0], -P[..., 2], P[..., 1]]


if __name__ == "__main__":
    av = Avatar()
    M = av.mundo(0)
    for n in ("Hips", "Neck", "Head", "LeftLeg", "LeftFoot", "RightFoot", "LeftHand"):
        print(n, np.round(M[av.idx[n]][:3, 3], 3))
    vs = av.pele(0)
    for m, v in zip(av.malhas, vs): print(m["nome"], m["papel"], np.round(v.min(0), 3), np.round(v.max(0), 3))
