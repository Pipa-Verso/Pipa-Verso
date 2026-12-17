# -*- coding: utf-8 -*-
"""MÃO × CARRETEL NA MALHA (sem Unity, sem Blender aberto), em TODOS os quadros das 8 animações do item 14.
 • Mão: a malha skinada do avatar Genies do .blend aprovado (objeto 'Default', 5670 vértices, pesos de pele por grupo *Bind),
   posada por LBS com os ossos do FBX aprovado em cada quadro (o MESMO esqueleto do jogo), com a torção mão × antebraço repartida
   ¼ ½ ¾ nos ForeArmTwist*Bind como no pose_i14_*.json. Vértices: os que têm peso nas mãos (Hand/dedos *Bind) — palma e dedos.
 • Carretel: o sólido medido da malha do Carretel_Novo (abas |x| 0,0715–0,0800 m, raio 0,110; miolo raio 0,088), no lugar e giro
   do i14_carretel.json (espaço do jogo) convertido de volta para o armature.
 • Mede por quadro: penetração máxima (mm, vértice dentro do sólido) e folga mínima (mm) de cada mão.
 • corrigir(): onde algum vértice entra > 0,5 mm, o carretel é EMPURRADO para fora (translação mínima, sem giro e sem mexer na
   animação), até penetração ≤ 0,5 mm; a correção é suavizada entre quadros vizinhos (sem tremor) e gravada no i14_carretel.json.
Uso: python malha_mao_carretel.py medir | corrigir <saida.json>"""
import sys, os, json, math
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import fbx_leitor as F
import converter_poses as C
import malha_blend as MB

QUADROS = {"pinca": 61, "recolher": 31, "puxada": 17, "girar": 49, "pegar_fio": 31, "lancamento": 37, "chegada": 37, "emenda": 121}
M3 = C.M


def sdf_carretel(q):
    """Distância assinada (m) ao sólido do carretel, q no referencial dele (eixo X). < 0 = dentro."""
    x = np.abs(q[:, 0]); r = np.hypot(q[:, 1], q[:, 2])
    def cil(cx, h, R):
        dx = np.abs(x - cx) - h; dr = r - R
        fora = np.hypot(np.maximum(dx, 0), np.maximum(dr, 0))
        return fora + np.minimum(np.maximum(dx, dr), 0)
    return np.minimum(cil(0.07575, 0.00425, 0.110), cil(0.0, 0.0715, 0.088))


def preparar():
    cena = F.Cena(r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx")
    rr = {o: np.array(v) for o, v in json.load(open(os.path.join(AQUI, "repouso_genies_armature.json"))).items()}
    for o in rr: u, _, vt = np.linalg.svd(rr[o]); rr[o] = u @ vt
    id2 = {mid: nm for mid, (nm, _, _) in cena.modelos.items()}
    pai = {id2[c]: id2[p] for c, p in cena.pai.items()}
    g0 = cena.globais(cena.takes()['pinca'][0], 0); A0i = np.linalg.inv(g0['Genies'])
    RR = dict(rr); P0 = {'Hips': (A0i @ g0['Hips'])[:3, 3]}
    def rot_rest(o):
        if o not in RR: RR[o] = rot_rest(pai[o]) @ F.euler(cena.modelos[cena.por_nome[o]][1].get('Lcl Rotation', [0, 0, 0]))
        return RR[o]
    def pos_rest(o):
        if o not in P0:
            T = np.array(cena.modelos[cena.por_nome[o]][1].get('Lcl Translation', [0, 0, 0]), dtype=float)
            P0[o] = pos_rest(pai[o]) + rot_rest(pai[o]) @ T
        return P0[o]
    V, _, grupos = MB.malha("OBDefault")
    Mo = MB.matriz_local("OBDefault")
    Va = (Mo[:3, :3] @ V.T).T + Mo[:3, 3]           # vértices no espaço do armature (repouso)
    # só mãos: vértices com peso em Hand/dedos (palma e dedos); pesos completos desses vértices para o LBS
    maos = {l: sorted({i for g, (idx, w) in grupos.items() if g.startswith(l + "Hand") for i in idx}) for l in ("Left", "Right")}
    pesos = {}
    for g, (idx, w) in grupos.items():
        for i, wi in zip(idx, w): pesos.setdefault(i, []).append((g, wi))
    ossos = sorted({g for i in maos["Left"] + maos["Right"] for g, _ in pesos[i]})
    rest = {}
    for o in ossos:
        Mx = np.eye(4); Mx[:3, :3] = rot_rest(o); Mx[:3, 3] = pos_rest(o); rest[o] = Mx
    return cena, rr, Va, maos, pesos, ossos, rest


def pose_ossos(cena, rr, tk, i, ossos):
    sid, a, _ = cena.takes()[tk]
    g = cena.globais(sid, a + i * F.TICKS / 24); Ai = np.linalg.inv(g['Genies'])
    G = {}
    for o in set(ossos) | {"LeftForeArm", "RightForeArm", "LeftHand", "RightHand"}:
        Mx = Ai @ g[o]; Mx[:3, :3] = C.rot(Mx); G[o] = Mx
    for l in ("Left", "Right"):   # torção repartida (a mesma do pose_i14_*.json)
        pf, ph = G[l + "ForeArm"][:3, 3], G[l + "Hand"][:3, 3]; e = (ph - pf) / np.linalg.norm(ph - pf)
        T = C.torcao_mao(G[l + "ForeArm"][:3, :3], G[l + "Hand"][:3, :3], rr[l + "ForeArm"], rr[l + "Hand"], G[l + "ForeArm"][:3, :3].T @ e)
        for k in (1, 2, 3):
            n = f"{l}ForeArmTwist{k}Bind"
            if n in G: G[n][:3, :3] = C.eixo_rot(e, T * k / 4.0) @ G[n][:3, :3]
    return G


def skin(Va, idx, pesos, rest, G):
    out = np.zeros((len(idx), 3))
    for j, i in enumerate(idx):
        v = np.append(Va[i], 1.0); s = 0.0; acc = np.zeros(3)
        for o, w in pesos[i]:
            acc += w * (G[o] @ np.linalg.inv(rest[o]) @ v)[:3]; s += w
        out[j] = acc / s
    return out


def carretel_armature(dados, tk, i):
    t = next(x for x in dados["takes"] if x["nome"] == "pose_i14_" + tk)
    p = np.array(t["pos"][3 * i:3 * i + 3]); q = t["rot"][4 * i:4 * i + 4]
    x, y, z, w = q
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    Mx = np.eye(4); Mx[:3, :3] = M3.T @ R @ M3; Mx[:3, 3] = M3.T @ p
    return Mx


def medir(dados, prep=None, verbose=True):
    cena, rr, Va, maos, pesos, ossos, rest = prep or preparar()
    res = {}; por_quadro = {}
    for tk, n in QUADROS.items():
        r = {"Left": [], "Right": []}; pen = {"Left": [], "Right": []}
        for i in range(n):
            G = pose_ossos(cena, rr, tk, i, ossos)
            car = carretel_armature(dados, tk, i); ci = np.linalg.inv(car)
            for l in ("Left", "Right"):
                P = skin(Va, maos[l], pesos, rest, G)
                q = (ci[:3, :3] @ P.T).T + ci[:3, 3]
                d = sdf_carretel(q)
                r[l].append(float(d.min()) * 1000); pen[l].append(max(0.0, -float(d.min())) * 1000)
        por_quadro[tk] = {"esq_folga_mm": [round(v, 2) for v in r["Left"]], "dir_folga_mm": [round(v, 2) for v in r["Right"]]}
        res[tk] = {"esq_penetracao_max_mm": round(max(pen["Left"]), 2), "dir_penetracao_max_mm": round(max(pen["Right"]), 2),
                   "esq_folga_min_max_mm": (round(min(r["Left"]), 2), round(max(r["Left"]), 2)),
                   "dir_folga_min_mm": round(min(r["Right"]), 2)}
        if verbose: print(tk, res[tk])
    return res, por_quadro


def corrigir(dados, prep):
    """Empurra o carretel para fora onde a malha da mão entra (> 0,5 mm), sem girar; suaviza a correção nos quadros vizinhos."""
    cena, rr, Va, maos, pesos, ossos, rest = prep
    for tk, n in QUADROS.items():
        t = next(x for x in dados["takes"] if x["nome"] == "pose_i14_" + tk)
        desl = np.zeros((n, 3))   # no espaço do jogo (o mesmo do json)
        for i in range(n):
            G = pose_ossos(cena, rr, tk, i, ossos)
            P = np.vstack([skin(Va, maos[l], pesos, rest, G) for l in ("Left", "Right")])
            car = carretel_armature(dados, tk, i)
            extra = np.zeros(3)
            for _ in range(40):
                c2 = car.copy(); c2[:3, 3] += M3.T @ extra; ci = np.linalg.inv(c2)
                q = (ci[:3, :3] @ P.T).T + ci[:3, 3]; d = sdf_carretel(q)
                k = int(np.argmin(d))
                if d[k] >= -0.0004: break
                # gradiente numérico do sólido no vértice mais fundo (no referencial do carretel) -> para onde a mão sai
                h = 1e-4; gq = np.array([(sdf_carretel(q[k:k + 1] + np.eye(3)[a] * h)[0] - sdf_carretel(q[k:k + 1] - np.eye(3)[a] * h)[0]) / (2 * h) for a in range(3)])
                gq /= max(1e-9, np.linalg.norm(gq))
                gw = c2[:3, :3] @ gq                      # direção no armature em que o vértice sai do sólido
                extra += M3 @ (-gw * (-d[k] + 0.0002))    # o carretel anda para o lado oposto
            desl[i] = extra
        # suavização (sem tremor): máximo móvel de 5 quadros + média de 5, por eixo, mantendo cada quadro ≥ o necessário
        if np.abs(desl).max() > 0:
            nec = desl.copy()
            sm = np.array([desl[max(0, i - 2):i + 3].mean(0) for i in range(n)])
            for i in range(n):
                if np.linalg.norm(sm[i]) < np.linalg.norm(nec[i]): sm[i] = nec[i]
            desl = sm
        for i in range(n):
            for a in range(3): t["pos"][3 * i + a] = round(t["pos"][3 * i + a] + float(desl[i][a]), 5)
        print(tk, "correção máx (mm)", round(float(np.linalg.norm(desl, axis=1).max()) * 1000, 2))
    return dados


if __name__ == "__main__":
    modo = sys.argv[1]
    entrada = os.path.join(AQUI, "novo", "i14_carretel.json")
    dados = json.load(open(entrada))
    prep = preparar()
    print("mãos (vértices):", {k: len(v) for k, v in prep[3].items()}, "ossos da pele:", len(prep[5]))
    if modo == "medir":
        res, pq = medir(dados, prep)
        json.dump({"resumo": res, "por_quadro": pq}, open(os.path.join(AQUI, sys.argv[2] if len(sys.argv) > 2 else "mao_carretel_malha_antes.json"), "w"), indent=1)
    else:
        dados = corrigir(dados, prep)
        json.dump(dados, open(sys.argv[2], "w"))
        res, pq = medir(dados, prep)
        json.dump({"resumo": res, "por_quadro": pq}, open(os.path.join(AQUI, "mao_carretel_malha_depois.json"), "w"), indent=1)


def aproximar(dados, prep, tk, quadros, alvo=0.0075, limite=0.012):
    """Mão que SEGURA o carretel com folga entre 8 e 12 mm (emenda, q0–29 e q91–120, na malha: até 8,5 mm): o carretel chega até
    'alvo' da malha da mão esquerda, andando na normal da superfície dele no ponto mais perto (sem giro, sem mexer na animação)."""
    cena, rr, Va, maos, pesos, ossos, rest = prep
    t = next(x for x in dados["takes"] if x["nome"] == "pose_i14_" + tk)
    feito = {}
    for i in quadros:
        G = pose_ossos(cena, rr, tk, i, ossos)
        P = skin(Va, maos["Left"], pesos, rest, G)
        car = carretel_armature(dados, tk, i); ci = np.linalg.inv(car)
        q = (ci[:3, :3] @ P.T).T + ci[:3, 3]; d = sdf_carretel(q); k = int(np.argmin(d))
        if not (alvo < d[k] <= limite): continue
        h = 1e-4; gq = np.array([(sdf_carretel(q[k:k + 1] + np.eye(3)[a] * h)[0] - sdf_carretel(q[k:k + 1] - np.eye(3)[a] * h)[0]) / (2 * h) for a in range(3)])
        gq /= np.linalg.norm(gq)
        passo = M3 @ (car[:3, :3] @ gq) * (d[k] - alvo)     # o carretel vai na direção da mão (normal para fora no ponto mais perto)
        for a in range(3): t["pos"][3 * i + a] = round(t["pos"][3 * i + a] + float(passo[a]), 5)
        feito[i] = round(float(d[k] - alvo) * 1000, 2)
    print(tk, "aproximado (mm) por quadro:", feito)
    return dados


if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "emenda":
    pass
