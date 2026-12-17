# P12 (25/11/2026) - SIMULACAO FORA DO UNITY da pose de empinar do JOGADOR (pose_empinar_lados.json, quadros 0..30)
# sobre as malhas do disco (pele AvatarBase_*_6, moletom ReeloWear_Moletom_M1, regata/cueca do corpo base), com a forma
# "menino" (p11_menino.py = copia de FormaCorpo.cs) e o MESMO teste do p07_jogador_pele.cs: vertices cujo osso de maior
# peso e de braco (nome com Arm/Hand, sem Shoulder), fora da costura + 1 aresta, dentro da superficie do tronco
# (triangulos com os 3 vertices de Spine/Hips/Chest/Neck) da MESMA malha, por numero de voltas > 0,5; profundidade =
# distancia ao vertice de tronco mais perto. E uma ESTIMATIVA: nao tem o recorte da pele sob a roupa, nem o IK exato do
# CarretelNaMao (aproximado), nem a grade de 15 cm do medidor (aqui as voltas sao contra o tronco inteiro).
# Uso: python p12_simular.py [quadros=0-30] [--abrir G_ESQ,G_DIR] [--giro G_ESQ,G_DIR] [--sem-ik]
import sys, io, os, re, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI); sys.path.insert(0, os.path.join(AQUI, "..", "p11_manga_moletom"))
from p11_asset import ler_asset
from p11_menino import campo
import p12_esqueleto

PV = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
POSE = os.environ.get("P12_POSE", PV + "Resources/pose_empinar_lados.json")   # P12_POSE=<json> mede uma pose gerada (novo/)
PECAS = PV + "Resources/AvatarProprio/Pecas/"
CLAV_BLENDER = 0.007        # CarretelNaMao.cs:234 (ClaviculaBlender)

def qmat(q): return p12_esqueleto.qmat(q)
def eixo_ang(e, g):
    e = np.asarray(e, float); e = e / np.linalg.norm(e); a = np.radians(g)
    K = np.array([[0, -e[2], e[1]], [e[2], 0, -e[0]], [-e[1], e[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
def de_para(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); c = np.cross(a, b); s = np.linalg.norm(c)
    if s < 1e-9: return np.eye(3)
    return eixo_ang(c / s, np.degrees(np.arctan2(s, np.dot(a, b))))

_guid = None
def arquivo_do_guid(g):
    global _guid
    if _guid is None:
        _guid = {}
        for d, _, fs in os.walk(PV + "AvatarProprio"):
            for f in fs:
                if f.endswith(".asset.meta"):
                    m = re.search(r"guid: ([0-9a-f]{32})", io.open(os.path.join(d, f), encoding="utf-8").read())
                    if m: _guid[m.group(1)] = os.path.join(d, f[:-5])
    return _guid.get(g)

def partes(peca, masculino=True):
    t = io.open(PECAS + peca + ".asset", encoding="utf-8").read()
    if masculino and re.search(r"partesMasculino:\s*\n\s*- malha", t): bloco = t.split("partesMasculino:")[1]
    else: bloco = t.split("partes:")[1].split("ossosExtras:")[0]
    out = []
    for m in re.finditer(r"- malha: \{fileID: \d+, guid: ([0-9a-f]{32})[^\n]*\n(.*?)ossoRaiz: (\S+)\s*\n\s*papel: (\S+)", bloco, re.S):
        out.append(dict(guid=m.group(1), ossos=re.findall(r"^\s+- (\S+)\s*$", m.group(2), re.M), papel=m.group(4)))
    return out

def BRACO(n): return ("Arm" in n or "Hand" in n) and "Shoulder" not in n            # p07_jogador_pele.cs:22
def TRONCO(n): return any(k in n for k in ("Spine", "Hips", "Chest", "Neck"))       # p07_jogador_pele.cs:23

class Avatar:
    def __init__(s):
        d = json.load(io.open(POSE, encoding="utf-8"))
        s.nomes = d["ossos"]; s.nq = d["quadros"]; n = len(s.nomes)
        s.rot = np.array(d["rot"], float).reshape(s.nq, n, 4); s.quadril = np.array(d["quadril"], float).reshape(s.nq, 3)
        s.esq = p12_esqueleto.ler()
        # REPOUSO = pose de LIGACAO das malhas (pose A), nao a do prefab (pose T): as rotacoes do json sao relativas a ela
        # (PoseCalculadaGenies.cs:173-220). Osso com bindpose: inversa dela; osso sem (LeftArm, Spine...): pelo descendente
        # mais proximo que tem, descontando o caminho local do prefab.
        ps = partes("AvatarBase_recmdZ4c4ENEO817")[6]; a = ler_asset(arquivo_do_guid(ps["guid"]))
        lig = {n: np.linalg.inv(a["bp"][i]) for i, n in enumerate(ps["ossos"])}
        filhos = {}
        for k, v in s.esq.items(): filhos.setdefault(v["pai"], []).append(k)
        def ligacao(k):
            if k in lig: return lig[k]
            fila = [(c, np.linalg.inv(s.esq[k]["M"]) @ s.esq[c]["M"]) for c in filhos.get(k, [])]
            while fila:
                c, L = fila.pop(0)
                if c in lig: return lig[c] @ np.linalg.inv(L)
                fila += [(g, L @ np.linalg.inv(s.esq[c]["M"]) @ s.esq[g]["M"]) for g in filhos.get(c, [])]
            return None
        s.Jlig = {}
        for k in s.esq:
            M = ligacao(k); s.Jlig[k] = M[:3, 3].copy() if M is not None else s.esq[k]["pos"].copy()
        s.J = {k: v + campo(v)[0] for k, v in s.Jlig.items()}                  # juntas com a forma menino
        s.ordem = [k for k in s.nomes if k in s.esq]
    def animado(s, osso):
        while osso is not None and osso not in s.nomes: osso = s.esq[osso]["pai"] if osso in s.esq else None
        return osso
    def posar(s, f, abrir=(0.0, 0.0), giro=(0.0, 0.0), ik=True):
        """D (rotacao de mundo em relacao ao repouso) e posicao de cada osso animado no quadro f, com:
        ik: o deslocamento lateral das maos do CarretelNaMao.OmbrosDoBlender (aproximado por 2 ossos);
        abrir (esq, dir): graus de abducao a mais no ombro (eixo frente-tras do tronco; a mao se afasta);
        giro (esq, dir): graus em volta do eixo ombro->punho (cotovelo para fora; a mao NAO sai do lugar)."""
        D = {k: qmat(s.rot[f, i]) for i, k in enumerate(s.nomes)}; P = {}
        def fk():
            for k in s.ordem:
                pai = s.animado(s.esq[k]["pai"])
                P[k] = s.quadril[f].copy() if k == "Hips" or pai is None else P[pai] + D[pai] @ (s.J[k] - s.J[pai])
        fk()
        for li, (lado, sg) in enumerate((("Left", -1.0), ("Right", 1.0))):
            cl, br, an, ma = lado + "Shoulder", lado + "Arm", lado + "ForeArm", lado + "Hand"
            if ik:
                dx = sg * CLAV_BLENDER - P[cl][0]; alvo = P[ma] + np.array([dx, 0, 0]); dica = P[an] + np.array([dx, 0, 0])
                l1 = np.linalg.norm(P[an] - P[br]); l2 = np.linalg.norm(P[ma] - P[an]); v = alvo - P[br]
                dist = min(np.linalg.norm(v), l1 + l2 - 1e-6); u = v / np.linalg.norm(v)
                a = (l1 * l1 - l2 * l2 + dist * dist) / (2 * dist); h = np.sqrt(max(l1 * l1 - a * a, 0.0))
                w = (dica - P[br]) - np.dot(dica - P[br], u) * u; w = w / np.linalg.norm(w)
                cot = P[br] + a * u + h * w; mao = P[br] + dist * u
                R1 = de_para(P[an] - P[br], cot - P[br]); R2 = de_para(R1 @ (P[ma] - P[an]), mao - cot)
                D[br] = R1 @ D[br]; D[an] = R2 @ R1 @ D[an]; fk()      # a mao guarda a rotacao (mao.rotation = rm)
            extra = np.eye(3)
            if giro[li]:
                extra = eixo_ang(P[ma] - P[br], sg * giro[li]) @ extra     # positivo = cotovelo para FORA (conferido: a abd sobe)
            if abrir[li]:
                up = P["Neck"] - P["Hips"]; up /= np.linalg.norm(up)
                dr = P["RightArm"] - P["LeftArm"]; dr -= up * np.dot(dr, up); dr /= np.linalg.norm(dr)
                fr = np.cross(dr, up)                               # eixo frente-tras do tronco
                R = eixo_ang(fr, abrir[li]); v = P[ma] - P[br]
                if np.dot(R @ v - v, sg * dr) < 0: R = eixo_ang(fr, -abrir[li])
                extra = R @ extra
            if giro[li] or abrir[li]:
                for k in s.ordem:
                    if k.startswith(lado) and ("Arm" in k or "Hand" in k) and "Shoulder" not in k: D[k] = extra @ D[k]
                fk()
        return D, P
    def abd(s, P, lado="Left"):
        """a mesma conta do p07_jogador_pele.cs:54-56 (abducao do ombro no plano frontal do tronco) + quanto o braco vai a frente"""
        up = P["Neck"] - P["Hips"]; up /= np.linalg.norm(up)
        dr = P["RightArm"] - P["LeftArm"]; dr -= up * np.dot(dr, up); dr /= np.linalg.norm(dr)
        sup = P[lado + "ForeArm"] - P[lado + "Arm"]; sup /= np.linalg.norm(sup); sg = -1.0 if lado == "Left" else 1.0
        fr = np.cross(dr, up)
        return np.degrees(np.arctan2(sg * np.dot(sup, dr), -np.dot(sup, up))), np.degrees(np.arcsin(np.clip(np.dot(sup, fr), -1, 1)))

class Malha:
    def __init__(s, av, arquivo, ossos, rotulo):
        a = ler_asset(arquivo); s.rotulo = rotulo; s.nv = a["nv"]; s.tri = a["tri"]; s.ossos = ossos; nb = len(ossos)
        W = np.zeros((s.nv, nb)); np.add.at(W, (np.repeat(np.arange(s.nv), 4), a["I"].ravel()), a["W"].ravel()); s.W = W
        po = a["po"][:nb]; s.d = campo(po); s.base = a["pos"] + campo(a["pos"]) - W @ s.d
        s.anc = [av.animado(o) for o in ossos]
        dom = a["I"][np.arange(s.nv), a["W"].argmax(1)]; nomes = [ossos[i] for i in dom]
        s.cls = np.array([1 if BRACO(n) else 2 if TRONCO(n) else 0 for n in nomes]); s.esq = np.array([n.startswith("Left") for n in nomes])
        c = s.cls[s.tri]; cost = np.zeros(s.nv, bool); cost[s.tri[(c == 1).any(1) & (c == 2).any(1)].ravel()] = True
        viz = cost.copy(); viz[s.tri[cost[s.tri].any(1)].ravel()] = True; s.viz = viz
        s.T = s.tri[(c == 2).all(1)]
    def posar(s, av, D, P):
        out = np.zeros((s.nv, 3))
        for b, a in enumerate(s.anc):
            w = s.W[:, b]; m = w > 0
            if not m.any(): continue
            if a is None: out[m] += w[m, None] * (s.base[m] + s.d[b]); continue
            out[m] += w[m, None] * (P[a] + (s.base[m] + s.d[b] - av.J[a]) @ D[a].T)
        return out
    def dentro(s, Q):
        tv = Q[s.cls == 2]; cand = np.where((s.cls == 1) & ~s.viz)[0]
        if len(tv) == 0 or len(cand) == 0 or len(s.T) == 0: return []
        A, B, C = Q[s.T[:, 0]], Q[s.T[:, 1]], Q[s.T[:, 2]]; res = []
        lo, hi = tv.min(0) - 0.02, tv.max(0) + 0.02; cand = cand[((Q[cand] > lo) & (Q[cand] < hi)).all(1)]
        for i in cand:
            a, b, c = A - Q[i], B - Q[i], C - Q[i]
            la, lb, lc = np.linalg.norm(a, axis=1), np.linalg.norm(b, axis=1), np.linalg.norm(c, axis=1)
            num = np.einsum("ij,ij->i", a, np.cross(b, c))
            den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, c) * lb + np.einsum("ij,ij->i", b, c) * la
            if abs((2 * np.arctan2(num, den)).sum() / (4 * np.pi)) > 0.5:
                res.append((int(i), float(np.sqrt(((tv - Q[i]) ** 2).sum(1).min())), bool(s.esq[i])))
        return res

def carregar(av, lista):
    ms = []
    for peca, idx in lista:
        ps = partes(peca)
        for ip in (idx if idx is not None else range(len(ps))):
            f = arquivo_do_guid(ps[ip]["guid"])
            if f is None: print("  (malha nao achada no disco:", peca, ip, ")"); continue
            try: ms.append(Malha(av, f, ps[ip]["ossos"], "%s_%d [%s]" % (peca, ip, ps[ip]["papel"])))
            except Exception as e: print("  (malha nao lida:", peca, ip, type(e).__name__, e, ")")
    return ms

# o que o save do Eduardo veste (avatarGenies do jogador.json): corpo masculino, moletom e as 2 pecas WardrobeGear
JOGADOR = [("AvatarBase_recmdZ4c4ENEO817", [6, 7, 8]), ("ReeloWear_Moletom_M1", None),
           ("WardrobeGear_recnwFj2R1lC6rJhF", None), ("WardrobeGear_d506d6266ee70d95", None)]

if __name__ == "__main__":
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
    arg = [a for a in sys.argv[1:] if not a.startswith("--") and "-" in a and "," not in a]
    q0, q1 = (int(x) for x in (arg[0] if arg else "0-30").split("-"))
    def par(n): return tuple(float(x) for x in sys.argv[sys.argv.index(n) + 1].split(",")) if n in sys.argv else (0.0, 0.0)
    abrir, giro, ik = par("--abrir"), par("--giro"), "--sem-ik" not in sys.argv
    av = Avatar(); ms = carregar(av, JOGADOR)
    print("pose %d quadros; clavicula esq. com a forma menino x=%.4f (CarretelNaMao.cs:231 diz 0,022 medido no jogo); abrir=%s giro=%s ik=%s"
          % (av.nq, av.J["LeftShoulder"][0], abrir, giro, ik))
    for m in ms:
        print("  malha %s: %d v; braco %d, tronco %d, costura+1 %d, tri tronco %d" % (m.rotulo, m.nv, (m.cls == 1).sum(), (m.cls == 2).sum(), m.viz.sum(), len(m.T)))
    tot = {m.rotulo: [0, 0.0, 0, 0, 0] for m in ms}; ab = []
    for f in range(q0, q1 + 1):
        D, P = av.posar(f, abrir, giro, ik); aE, fE = av.abd(P, "Left"); aD, fD = av.abd(P, "Right"); ab.append((aE, aD)); linha = []
        for m in ms:
            r = m.dentro(m.posar(av, D, P)); t = tot[m.rotulo]
            if r:
                ne = sum(x[2] for x in r); pr = max(x[1] for x in r)
                t[0] += 1; t[1] = max(t[1], pr); t[2] = max(t[2], len(r)); t[3] = max(t[3], ne); t[4] = max(t[4], len(r) - ne)
                linha.append("%s: %d v (%d esq/%d dir) %.1f mm" % (m.rotulo.split(" ")[0], len(r), ne, len(r) - ne, pr * 1000))
        print("q%02d abd esq %5.1f (frente %5.1f)  dir %5.1f (frente %5.1f) | %s" % (f, aE, fE, aD, fD, "; ".join(linha) if linha else "0 dentro"))
    ab = np.array(ab)
    print("RESUMO quadros %d-%d: abd esq %.1f..%.1f, dir %.1f..%.1f" % (q0, q1, ab[:, 0].min(), ab[:, 0].max(), ab[:, 1].min(), ab[:, 1].max()))
    for k, t in tot.items():
        print("  %s: %d de %d quadros com vertice dentro; pior %.1f mm; max %d v (esq %d, dir %d)" % (k, t[0], q1 - q0 + 1, t[1] * 1000, t[2], t[3], t[4]))
