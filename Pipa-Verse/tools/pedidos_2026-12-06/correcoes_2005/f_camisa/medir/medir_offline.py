# 06/12/2026 item 6: mede offline (sem Unity) a distância pele->camisa na pose de pedalar da bike.
# Lê as malhas .asset (YAML, m_VertexData em hex), pesos e bindposes, o esqueleto (EsqueletoAvatar.prefab) e
# Resources/pose_pedalar_bmx.json (rotação de cada osso relativa ao repouso, no espaço da raiz — como PoseCalculadaGenies).
import re, json, struct, sys, glob, os
import numpy as np
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
PECAS = A + "/Resources/AvatarProprio/Pecas"
FMT = {0: ('f', 4), 1: ('e', 2), 2: ('B', 1), 3: ('b', 1), 4: ('H', 2), 5: ('h', 2), 6: ('B', 1), 7: ('b', 1), 8: ('H', 2), 9: ('h', 2), 10: ('I', 4), 11: ('i', 4)}

def guid_path(g):
    for m in glob.glob(A + "/AvatarProprio/**/*.asset.meta", recursive=True):
        with open(m, encoding='utf-8', errors='ignore') as f:
            if ("guid: " + g) in f.read(200): return m[:-5]
    return None

def ler_malha(p):
    s = open(p, encoding='utf-8').read()
    nv = int(re.search(r"m_VertexCount: (\d+)", s).group(1))
    ch = re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", s.split("m_Channels:")[1].split("m_DataSize")[0])
    ch = [tuple(map(int, c)) for c in ch]
    data = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", s).group(1))
    # passo de cada stream e início (alinhado a 16)
    streams = {}
    for st, off, fm, dim in ch:
        if dim == 0: continue
        streams[st] = max(streams.get(st, 0), off + FMT[fm][1] * dim)
    inicio = {}; pos = 0
    for st in sorted(streams):
        inicio[st] = pos; pos += streams[st] * nv; pos = (pos + 15) // 16 * 16
    def canal(i):
        st, off, fm, dim = ch[i]
        if dim == 0: return None
        c, sz = FMT[fm]; stride = streams[st]
        out = np.zeros((nv, dim))
        for v in range(nv):
            b = inicio[st] + v * stride + off
            out[v] = struct.unpack_from("<" + c * dim, data, b)
        if fm in (2, 4): out /= (255.0 if fm == 2 else 65535.0)
        return out
    P, N, W, J = canal(0), canal(1), canal(12), canal(13)
    ifmt = int(re.search(r"m_IndexFormat: (\d+)", s).group(1))
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", s).group(1))
    idx = np.frombuffer(ib, dtype=np.uint16 if ifmt == 0 else np.uint32).astype(np.int64)
    bp = []
    for m in re.finditer(r"- e00: (\S+)\n" + "".join(r"\s+e%d%d: (\S+)\n" % (i, j) for i in range(4) for j in range(4) if (i, j) != (0, 0)), s.split("m_BindPose:")[1].split("m_BoneNameHashes")[0]):
        bp.append(np.array(list(map(float, m.groups()))).reshape(4, 4))
    return dict(P=P, N=N, W=W, J=J.astype(int), T=idx.reshape(-1, 3), BP=bp, nv=nv, cab=s[:60])

def partes(peca, masc):
    s = open(PECAS + "/" + peca + ".asset", encoding='utf-8').read()
    blocos = s.split("partesMasculino:")
    alvo = blocos[1] if masc and len(blocos) > 1 and "malha:" in blocos[1].split("escondeBaseMasculino")[0] else blocos[0]
    res = []
    for m in re.finditer(r"- malha: \{fileID: \d+, guid: ([0-9a-f]+).*?\n    ossos:\n((?:    - .*\n)+)    ossoRaiz: .*\n    papel: (\S+)", alvo):
        res.append((m.group(1), [l.strip()[2:] for l in m.group(2).splitlines()], m.group(3)))
    esc = re.search(r"\n  escondeBase%s: ([0-9a-f]*)" % ("Masculino" if masc else ""), s)
    escs = set(struct.unpack("<%di" % (len(esc.group(1)) // 8), bytes.fromhex(esc.group(1)))) if esc and esc.group(1) else set()
    return res, escs

# esqueleto
sk = open(A + "/Resources/AvatarProprio/EsqueletoAvatar.prefab", encoding='utf-8').read()
nomes = {m.group(1): m.group(2) for m in re.finditer(r"--- !u!1 &(\d+)\nGameObject:.*?m_Name: (\S+)", sk, re.S)}
tr = {}
for m in re.finditer(r"--- !u!4 &(\d+)\nTransform:(.*?)(?=\n--- |\Z)", sk, re.S):
    b = m.group(2)
    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b).group(1)
    q = [float(x) for x in re.search(r"m_LocalRotation: \{x: (\S+), y: (\S+), z: (\S+), w: (\S+)\}", b).groups()]
    p = [float(x) for x in re.search(r"m_LocalPosition: \{x: (\S+), y: (\S+), z: (\S+)\}", b).groups()]
    fa = re.search(r"m_Father: \{fileID: (\d+)\}", b).group(1)
    tr[m.group(1)] = (nomes.get(go), np.array(q), np.array(p), fa)
def qmat(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
mundo = {}
def M(fid):
    if fid in mundo: return mundo[fid]
    n, q, p, fa = tr[fid]
    R, T = qmat(q), p
    if fa in tr:
        Rp, Tp = M(fa); R, T = Rp @ R, Rp @ p + Tp
    mundo[fid] = (R, T); return mundo[fid]
pai = {}; rest = {}
for fid, (n, q, p, fa) in tr.items():
    if n is None: continue
    rest[n] = M(fid); pai[n] = tr[fa][0] if fa in tr else None

pose = json.load(open(A + "/Resources/pose_pedalar_bmx.json"))
no = len(pose["ossos"])
def deltas(f):
    D = {}
    for i, o in enumerate(pose["ossos"]):
        k = (f * no + i) * 4; D[o] = qmat(pose["rot"][k:k + 4])
    return D
def posar(D):
    # D herdado do ancestral mais próximo da pose; posição pela cadeia
    Dh, Pp = {}, {}
    def ir(n):
        if n in Pp: return
        pa = pai.get(n)
        if pa is None or pa not in rest:
            Dh[n] = D.get(n, np.eye(3)); Pp[n] = rest[n][1]; return
        ir(pa)
        Dh[n] = D.get(n, Dh[pa]); Pp[n] = Pp[pa] + Dh[pa] @ (rest[n][1] - rest[pa][1])
    for n in rest: ir(n)
    return Dh, Pp
def skin(m, ossos, Dh, Pp):
    P, N, W, J = m["P"], m["N"], m["W"], m["J"]
    out = np.zeros_like(P); on = np.zeros_like(N)
    for k in range(4):
        for b in np.unique(J[:, k]):
            sel = (J[:, k] == b) & (W[:, k] > 0)
            if not sel.any(): continue
            n = ossos[b]
            out[sel] += W[sel, k:k+1] * (Pp[n] + (P[sel] - rest[n][1]) @ Dh[n].T)
            on[sel] += W[sel, k:k+1] * (N[sel] @ Dh[n].T)
    on /= np.linalg.norm(on, axis=1, keepdims=True) + 1e-12
    return out, on

def raios(O, Dn, tri, tn, dentro=0.03, fora=0.06):
    # distância com sinal ao tecido virado para o mesmo lado (dot>=0.3); nan = sem tecido na janela
    res = np.full(len(O), np.nan)
    v0, e1, e2 = tri[:, 0], tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]
    for i in range(len(O)):
        o = O[i] - Dn[i] * dentro; d = Dn[i]
        perto = np.linalg.norm(tri.mean(1) - O[i], axis=1) < 0.12
        perto &= tn @ d >= 0.3
        if not perto.any(): continue
        a, b, c = v0[perto], e1[perto], e2[perto]
        p = np.cross(d, c); det = (b * p).sum(1); ok = np.abs(det) > 1e-12
        inv = np.where(ok, 1 / np.where(ok, det, 1), 0); s = o - a
        u = (s * p).sum(1) * inv; q = np.cross(s, b); w = (q @ d) * inv; t = (c * q).sum(1) * inv
        hit = ok & (u >= 0) & (u <= 1) & (w >= 0) & (u + w <= 1) & (t >= 0) & (t <= dentro + fora)
        if hit.any(): res[i] = t[hit].min() - dentro
    return res

def medir(pecaCima, masc=True, quadros=(0, 9, 18, 27)):
    base, _ = partes("AvatarBase_recmdZ4c4ENEO817", masc)
    pele = [(i, g, o) for i, (g, o, p) in enumerate(base) if p == "pele"]
    pc, esc = partes(pecaCima, masc)
    tec = [(ler_malha(guid_path(g)), o) for g, o, p in pc]
    linhas = []
    for ip, g, ossos in pele:
        mp = ler_malha(guid_path(g))
        if mp["nv"] < 3000: continue   # só o corpo (parte 6); cabeça fora
        # triângulos visíveis hoje: tira escondeBase da peça
        vis = [t for t in range(len(mp["T"])) if ip * 1000000 + t not in esc]
        vv = np.unique(mp["T"][vis].ravel())
        # região pelo osso dominante
        dom = np.array([ossos[mp["J"][v, np.argmax(mp["W"][v])]] for v in range(mp["nv"])])
        for f in ("repouso",) + tuple(quadros):
            if f == "repouso": Dh, Pp = posar({})
            else: Dh, Pp = posar(deltas(f))
            P, N = skin(mp, ossos, Dh, Pp)
            T = []; TN = []
            for mt, ot in tec:
                Pt, Nt = skin(mt, ot, Dh, Pp)
                T.append(Pt[mt["T"]]); TN.append(Nt[mt["T"]].mean(1))
            T = np.concatenate(T); TN = np.concatenate(TN); TN /= np.linalg.norm(TN, axis=1, keepdims=True) + 1e-12
            d = raios(P[vv], N[vv], T, TN)
            regs = {"costas": np.array([("Spine" in dom[v] or "Hips" in dom[v]) and N[v] @ Dh.get("Spine2", np.eye(3)) @ np.array([0, 0, -1]) > 0.5 for v in vv]),
                    "braco": np.array(["Arm" in dom[v] and "ForeArm" not in dom[v] for v in vv]),
                    "antebraco": np.array(["ForeArm" in dom[v] for v in vv])}
            for r, sel in regs.items():
                dd = d[sel & ~np.isnan(d)]
                if len(dd) == 0: linhas.append(f"{pecaCima} {('masc' if masc else 'fem')} q={f} {r}: sem pele sob tecido"); continue
                linhas.append(f"{pecaCima} {('masc' if masc else 'fem')} q={f} {r}: pele visível sob tecido={len(dd)} FORA(d<0)={int((dd<0).sum())} "
                              f"min={dd.min()*1000:.1f} p5={np.percentile(dd,5)*1000:.1f} p50={np.median(dd)*1000:.1f} mm")
    return linhas

if __name__ == "__main__":
    out = []
    # conferência do espaço: posição de repouso (prefab) x bindpose^-1 (malha)
    base, _ = partes("AvatarBase_recmdZ4c4ENEO817", True)
    for g, o, p in base:
        if p != "pele": continue
        m = ler_malha(guid_path(g))
        if m["nv"] < 3000: continue
        out.append("cabeçalho da malha (texto YAML): " + repr(m["cab"]))
        err = [np.linalg.norm(np.linalg.inv(m["BP"][i])[:3, 3] - rest[n][1]) for i, n in enumerate(o) if n in rest]
        out.append(f"espaço malha x esqueleto: {len(err)} ossos, erro máx {max(err)*1000:.2f} mm")
        out.append(f"frente do corpo: z médio dos dedos do pé {np.mean([m['P'][v,2] for v in range(m['nv']) if 'Toe' in o[m['J'][v,np.argmax(m['W'][v])]]]):.3f} m (calcanhar/quadril z~0)")
    for pc in sys.argv[1:] or ["ReeloWear_Moletom_M3", "ReeloWear_Moletom_M4", "WardrobeGear_91562e80731c78cc", "WardrobeGear_b7a46051fd012ecf"]:
        try: out += medir(pc)
        except Exception as e: out.append(f"{pc}: ERRO {e!r}")
        print("\n".join(out[-16:]), flush=True)
    open(os.path.dirname(os.path.abspath(__file__)) + "/../medida_offline.txt", "w", encoding="utf-8").write("\n".join(out) + "\n")
