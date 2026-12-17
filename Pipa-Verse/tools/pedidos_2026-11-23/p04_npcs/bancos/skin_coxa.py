# -*- coding: utf-8 -*-
"""P04 (25/11/2026): COXA ALTA com a PELE de verdade, fora do Unity. Lê medidas/pele_*.json (p04_dump_pele.cs: vértices da malha, pesos, bindposes,
matriz mundo e pai de cada osso no quadro, banco do lugar) e recalcula a pele por skinning linear (v = Σ w·M_osso·bindpose·v0):
  - coxa alta θ (0…30°, passo 1°): o osso UpLeg(Bind) gira θ em volta do eixo lateral passando pela articulação do quadril (o joelho SOBE); toda a cadeia
    filha gira junto, MENOS a canela (Leg) e os filhos dela, que voltam à orientação original (só transladam com o joelho) = o PesNoChaoNpc.LevantarCoxas;
  - para cada θ: subida pela PELVE (osso dominante Hips/UpLeg a ≤ 12 cm do quadril) com tampo sob cada vértice (±3 cm da altura do assento) e quadril
    sobre o tampo; 0 vértices do corpo dentro do banco e pelve a −2…+8 mm = SENTA; o menor θ que zera é o escolhido;
  - Biomecanica (limites de tools/animacao/biomecanica.py): flexão do quadril −20…125°, joelho 0…140°, tornozelo −35…+20° (o tornozelo não muda).
Uso: python -I skin_coxa.py <altura do assento> medidas/pele_*.json"""
import sys, os, json, math
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
import importlib.util
spec = importlib.util.spec_from_file_location("an", os.path.join(AQUI, "analisa_sentado.py")); an = importlib.util.module_from_spec(spec); spec.loader.exec_module(an)
SUBIDA_MAX = float(os.environ.get("SUBIDA_MAX", "0.32"))
LIM = {"quadril_flex": (-20, 125), "joelho": (0, 140)}
def M(a): return np.array(a, float).reshape(4, 4, order="F")
def base(n): return n[:-4] if n.endswith("Bind") else n
def carregar(arq):
    d = json.load(open(arq, encoding="utf-8")); W = [M(m) for m in d["osso_mundo"]]; nomes = d["osso_nome"]; pai = d["osso_pai"]
    peles = []
    for p in d["peles"]:
        v0 = np.array(p["v"], float).reshape(-1, 3); w = np.array(p["w"], float).reshape(-1, 8); bind = [M(b) for b in p["bind"]]
        peles.append((v0, w, bind, p["ossos"]))
    A = np.array(d["A"], float).reshape(-1, 3); AT = np.array(d["AT"], int).reshape(-1, 3)
    return d, W, nomes, pai, peles, A, AT
def pele(W, peles):
    out, dom = [], []
    for v0, w, bind, ossos in peles:
        vh = np.c_[v0, np.ones(len(v0))]; acc = np.zeros((len(v0), 3))
        for k in range(4):
            idx = w[:, k].astype(int); wk = w[:, 4 + k]
            for b in np.unique(idx[wk > 0]):
                o = ossos[b] if b < len(ossos) else -1
                if o < 0: continue
                Mk = W[o] @ bind[b]; sel = (idx == b) & (wk > 0)
                acc[sel] += wk[sel, None] * (vh[sel] @ Mk.T)[:, :3]
        out.append(acc); dom.append(np.array([ossos[int(b)] if int(b) < len(ossos) else -1 for b in w[:, 0]]))
    return np.vstack(out), np.concatenate(dom)
def filhos(pai, r):
    s = {r}; mudou = True
    while mudou:
        mudou = False
        for i, p in enumerate(pai):
            if p in s and i not in s: s.add(i); mudou = True
    return s
def _ossos(nomes, prefixo):
    return [i for i, n in enumerate(nomes) if base(n) == prefixo or base(n).startswith(prefixo + "Twist")]
def _junta(W, nomes, prefixo):
    """posição da articulação: o próprio osso se existir, senão o Twist1 (o mais perto do pai)."""
    for alvo in (prefixo, prefixo + "Twist1", prefixo + "Twist2", prefixo + "Twist3"):
        i = next((i for i, n in enumerate(nomes) if base(n) == alvo), None)
        if i is not None: return W[i][:3, 3]
    return None
def coxa_alta(W, nomes, pai, theta, lado_eixo):
    """25/11 (P04, depois da V5d): a pele Genies só traz os ossos Twist (LeftUpLegTwist1..3, LeftLegTwist1..3, LeftFoot) — o UpLeg/Leg
    não está no despejo e a versão antiga não girava NADA (todos os ângulos iguais). Coxa = UpLeg + UpLegTwist*, pivô = o mais perto do
    quadril; canela = Leg + LegTwist* + Foot + filhos (só transladam com o joelho)."""
    W2 = list(W)
    for lado in ("Left", "Right"):
        coxa = _ossos(nomes, lado + "UpLeg"); can = _ossos(nomes, lado + "Leg")
        pe = [i for i, n in enumerate(nomes) if base(n).startswith(lado + "Foot") or base(n).startswith(lado + "Toe")]
        if not coxa or not can: continue
        piv = _junta(W, nomes, lado + "UpLeg"); joelho0 = _junta(W, nomes, lado + "Leg")
        for sinal in (-1, 1):
            k = lado_eixo / np.linalg.norm(lado_eixo); c, s_ = math.cos(sinal * theta), math.sin(sinal * theta)
            R = c * np.eye(3) + s_ * np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]]) + (1 - c) * np.outer(k, k)
            if (R @ (joelho0 - piv) + piv)[1] >= joelho0[1] - 1e-6: break
        T = np.eye(4); T[:3, :3] = R; T[:3, 3] = piv - R @ piv
        canela = set(can) | set(pe)
        for i in list(canela): canela |= filhos(pai, i)
        for i in coxa: W2[i] = T @ W[i]
        dj = (T @ np.r_[joelho0, 1])[:3] - joelho0
        for i in canela: W2[i] = W[i].copy(); W2[i][:3, 3] += dj
    return W2
def angulos(W2, nomes):
    res = {}
    for lado in ("Left", "Right"):
        def f(n): return _junta(W2, nomes, lado + n)
        q, j, t, h = f("UpLeg"), f("Leg"), f("Foot"), next((W2[i][:3, 3] for i, x in enumerate(nomes) if base(x) == "Spine"), None)
        if q is None or j is None or t is None: continue
        a, b = q - j, t - j; joelho = 180 - math.degrees(math.acos(np.clip(a @ b / np.linalg.norm(a) / np.linalg.norm(b), -1, 1)))
        tronco = (h - q) if h is not None else np.array([0, 1, 0]); coxa = j - q
        qf = 180 - math.degrees(math.acos(np.clip(tronco @ coxa / np.linalg.norm(tronco) / np.linalg.norm(coxa), -1, 1)))
        res[lado] = (qf, joelho)
    return res
def main():
    assento = float(sys.argv[1]); arq = sys.argv[2]
    d, W, nomes, pai, peles, A, AT = carregar(arq)
    if len(A) == 0 or len(AT) == 0: print("ABORTA: despejo da pele SEM a malha do banco (refazer o despejo)"); sys.exit(2)
    g = an.Paridade(A, AT)
    print(f"MEDIU {sum(len(p[0]) for p in peles)} vértices do corpo, {len(A)} do banco, {len(nomes)} ossos")
    q = np.array(d["quadril"], float); fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw); eixo = np.cross([0, 1, 0], fw)
    hips = next(i for i, n in enumerate(nomes) if base(n) == "Hips")
    def tampo(X):
        t = g.topo_abaixo(X + np.array([0, 0.40, 0])); return np.where(np.isfinite(t) & (np.abs(t - assento) < 0.03), t, np.nan)
    for graus in range(0, 31):
        W2 = coxa_alta(W, nomes, pai, math.radians(graus), eixo) if graus else W
        P, dom = pele(W2, [(v0, w, bind, os_) for v0, w, bind, os_ in peles])
        nomes_dom = np.array([base(nomes[o]) if o >= 0 else "" for o in dom]); hz = np.hypot(P[:, 0] - q[0], P[:, 2] - q[2])
        pelve = (nomes_dom == "Hips") | (np.char.find(nomes_dom.astype(str), "UpLeg") >= 0) & (hz < 0.12)
        melhor = None; motivo = "pelve fora do tampo"; s_min = None
        for kk in range(0, 61):
            f = (1 if kk % 2 == 1 else -1) * ((kk + 1) // 2) * 0.01
            if f < -0.05 or f > 0.30: continue
            Wp = P[pelve] + fw * f; t = tampo(Wp)
            if np.isnan(t).mean() > 0.10 or np.isnan(tampo((q + fw * f)[None, :])[0]): continue
            s = float(np.nanmax(t - Wp[:, 1])) + 0.001
            if s > SUBIDA_MAX or s < -0.04:
                s_min = s if s_min is None else min(s_min, s); motivo = f"subida precisa {s_min*100:.0f} cm (> 32 cm: corpo afundado)" if s_min > 0.32 else f"subida {s_min*100:.0f} cm < −4 cm"; continue
            n = int(g.dentro(P + fw * f + np.array([0, s, 0])).sum()); gap = float(np.nanmin(Wp[:, 1] + s - t))
            if melhor is None or n < melhor[0]: melhor = (n, f, s, gap)
            if n == 0 and -0.002 <= gap <= 0.008: break
        ang = angulos(W2, nomes)
        bio = len(ang) == 2 and all(LIM["quadril_flex"][0] <= qf <= LIM["quadril_flex"][1] and LIM["joelho"][0] <= jo <= LIM["joelho"][1] for qf, jo in ang.values())
        txt = f"coxa alta {graus}°: " + (f"{melhor[0]} vért dentro, subida {melhor[2]*100:.1f} cm, avanço {melhor[1]*100:.0f} cm, pelve {melhor[3]*1000:+.1f} mm" if melhor else motivo) + \
              " | " + ", ".join(f"{l}: quadril {a[0]:.0f}°, joelho {a[1]:.0f}°" for l, a in ang.items()) + f" | Biomecanica {'OK' if bio else 'FORA'}"
        print(txt)
        if melhor and melhor[0] == 0 and -0.002 <= melhor[3] <= 0.008 and bio: print(f"ESCOLHIDO: {graus}°"); return
    print("SEM SOLUÇÃO até 30° -> lugar recusado")
if __name__ == "__main__": main()
