# I07c (30/11/2026) — o RESTO do remendo (Preenchimento_frestas) vira piso de verdade e sai.
# Partida = estado depois do i07b (novos/ do gerar_b.py, aplicado no b19). Saída em novos_c/.
#
# TODO remendo de chão (até 0,5 m, material de chão): o que conflita com um piso (coplanar ±5 mm ou saliente até 12 cm na
# parte sobreposta) e o que é o único chão ali (encosta só pela borda):
#   - a parte dele que NENHUM piso cobre vira piso da malha dona daquele material, na mesma grade de 4 m da MalhaViaria:
#       calçada (Rua_Calcada / _Arena / _Centro / _LajeNova e os demais pisos) -> MalhaViaria/Calcadas (Calcadas_t18), submalha do material
#       asfalto (Rua_Asfalto, Asfalto.002) -> MalhaViaria/Asfalto (R1_MalhaViaria_Asfalto), submalha 0
#       grama/terra de canteiro -> MalhaViaria/Canteiros_centrais, submalha 0
#     altura = PLANO do próprio triângulo de remendo que se via ali (cada pedaço no seu plano, ny > 0,9: nada inclina);
#     onde duas camadas se sobrepõem, a de cima ganha e a de baixo só preenche o resto (sem camada dupla);
#     UV do mundo igual ao da malha dona (Calcadas 0,5/m, Asfalto 1/6 m, Canteiros 1/3 m) -> textura sem emenda;
#     a colisão da malha dona recebe os mesmos triângulos;
#   - o triângulo de remendo SAI do Preenchimento.
import os, re, sys, json, glob, hashlib
import numpy as np
import mapbox_earcut as earcut
import shapely
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
from shapely.geometry.polygon import orient
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
import gerar_b as G
from analisar import tris_sub
from malha_unity import ler, regravar_indices
from mundo import MF, mundo
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
RB = json.load(open(os.path.join(AQUI, "novos", "relatorio.json"), encoding="utf-8")); ARQ_B = RB["arquivos"]
def depois_b(rp):   # estado depois do i07b (= partida do i07c)
    return os.path.join(AQUI, "novos", ARQ_B[rp]["novo"]) if rp in ARQ_B else os.path.join(G.UNITY, rp)
RODADA = int(os.environ.get("I07C_RODADA", "1"))
def atual(rp):   # rodada 1: depois do i07b; rodada 2+: em cima do que a rodada anterior gravou em novos_c/
    if RODADA > 1:
        p = os.path.join(AQUI, "novos_c", rp.replace("/", "__"))
        if os.path.exists(p): return p
    return depois_b(rp)
RP_CAL = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset"
RP_PRE = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset"
RP_ASF = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Asfalto.asset"
RP_CAN = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Canteiros_centrais.asset"
COL = {RP_CAL: os.path.relpath(G.achar_guid("a6cf25cbc4a945b4d949d32edba5cbba"), G.UNITY).replace("\\", "/"),
       RP_ASF: os.path.relpath(G.achar_guid("003583c1491b30846b6b8533ab8e4e23"), G.UNITY).replace("\\", "/")}
UVM = {RP_CAL: 0.5, RP_ASF: 1 / 6, RP_CAN: 1 / 3}
PRE_MAT = ['calcada', 'Rua_Calcada_Arena', 'Rua_Calcada', 'tri_pedra', 'Rua_Asfalto', 'EN_Concreto', 'Fachada_Pedra', 'Piso_pedra_creme', 'Rua_Calcada_Centro',
           'Asfalto.002', 'Pedra_terreo', 'Calcada_rua', 'Piso_intertravado', 'Grama_canteiro', 'Pedra_mureta', 'Madeira_clara', 'Passeio_concreto', 'Concreto_claro',
           'Metal_cinza', 'Piso_interno', 'LN_piso', 'Pavilhao_laje', 'Calcada_mosaico', 'LN_concreto', 'LN_muro', 'Piso_madeira', 'Piso_pedra_cinza', 'Piso_pedra_laranja',
           'Piso_borda_terracota', 'Metal_preto', 'Rua_Calcada_LajeNova', 'Madeira_clara.001', 'LN_muro_claro', 'Terra_canteiro', 'Piso_xadrez', 'LN_degrau', 'Esquadria', 'Pedra_bege']
NAO_PISO = {'Madeira_clara', 'Madeira_clara.001', 'Metal_cinza', 'Pavilhao_laje', 'LN_muro', 'LN_muro_claro', 'Metal_preto', 'Esquadria'}
def dono(k):
    n = PRE_MAT[k]
    if n in ("Rua_Asfalto", "Asfalto.002"): return (RP_ASF, 0)
    if n in ("Grama_canteiro", "Terra_canteiro"): return (RP_CAN, 0)
    # 02/12/2026 item 04: Rua_Calcada_Centro (o "chão azul" tirado no T06b) NUNCA volta para a submalha 2 da Calcadas: vira o pedrisco (0).
    return (RP_CAL, {"Rua_Calcada_Arena": 1, "Rua_Calcada_LajeNova": 3}.get(n, 0))

class Pisos:
    """faces de cima de todo piso (estado depois do i07b), em grade de 2 m (numpy)"""
    def __init__(self, ny_min=0.9):
        gmap = {}
        for g, (fid, guid) in MF.items(): gmap.setdefault(guid, []).append((g, fid))
        rps = [RP_CAL, RP_ASF, "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset",
               "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset"]
        rps += [os.path.relpath(p, G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_*.asset"))]
        rps += [os.path.relpath(p, G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/**/*.asset"), recursive=True)
                if not any(x in p for x in ("Preenchimento_frestas", "Calcadas", "Chao_grama", "Sinalizacao", "LN_R1_Q", "R1_MalhaViaria_Asfalto"))]
        tris = []
        for rp in dict.fromkeys(rps):
            meta = os.path.join(G.UNITY, rp) + ".meta"
            if not os.path.exists(meta): continue
            guid = re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read(300)).group(1)
            for g, fid in gmap.get(guid, []):
                if g not in G.go_tr or G.GO.get(g, {}).get("ativo") == "0": continue
                P0, R, S0 = mundo(G.go_tr[g])
                try: m, _ = G.ler_doc(atual(rp), fid)
                except Exception: continue
                if m["nv"] == 0 or not m["subs"]: continue
                P = m["pos"].astype(np.float64) * np.array(S0) + np.array(P0)
                for k in range(len(m["subs"])):
                    T = tris_sub(m, k)
                    if not len(T): continue
                    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; n = np.cross(b - a, c - a); L = np.linalg.norm(n, axis=1) + 1e-15
                    T = T[(np.abs(n[:, 1]) / L > ny_min) & (L > 2e-7)]
                    if len(T): tris.append(P[T])
        self.T = np.vstack(tris); self.idx = {}
        mn = np.floor(self.T[:, :, [0, 2]].min(1) / 2).astype(int); mx = np.floor(self.T[:, :, [0, 2]].max(1) / 2).astype(int)
        for j in range(len(self.T)):
            for gx in range(mn[j, 0], mx[j, 0] + 1):
                for gz in range(mn[j, 1], mx[j, 1] + 1): self.idx.setdefault((gx, gz), []).append(j)
    def todas(self, x, z):
        out = []
        for j in self.idx.get((int(np.floor(x / 2)), int(np.floor(z / 2))), []):
            a, b, c = self.T[j]; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
            if abs(d) < 1e-14: continue
            u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
            if u >= -1e-7 and v >= -1e-7 and u + v <= 1 + 1e-7: out.append(float(a[1] + u * v0[1] + v * v1[1]))
        return out
    def perto(self, x, z, r=0.05):
        ys = []
        for dx in (-r, 0, r):
            for dz in (-r, 0, r): ys += self.todas(x + dx, z + dz)
        return max(ys) if ys else None
    def indices(self, caixa):
        x0, z0, x1, z1 = caixa; js = set()
        for gx in range(int(np.floor(x0 / 2)), int(np.floor(x1 / 2)) + 1):
            for gz in range(int(np.floor(z0 / 2)), int(np.floor(z1 / 2)) + 1): js.update(self.idx.get((gx, gz), []))
        return js
    def poligonos(self, caixa):
        return [Polygon([(p[0], p[2]) for p in self.T[j]]) for j in self.indices(caixa)]

SUB_PAREDE = {RP_CAL: 4, RP_CAN: 1}   # 01/12/2026 (bug 5): submalha da guia na malha dona (asfalto: sem parede)
PROF_PAREDE = 0.60                     # sem piso embaixo do lado de fora: a parede desce isto abaixo do topo
def paredes_c(F, itens, pis, aceitos, plano):
    """01/12/2026 (bug 5): paredes (face para FORA) no contorno da peça inteira F onde o lado de fora (5 cm) não tem piso da
    mesma altura (existente ou novo). Topo = plano do remendo dono daquele ponto da borda; base = piso mais alto que houver
    embaixo do lado de fora - 5 cm, ou PROF_PAREDE abaixo do topo. Devolve V, N, TG, UV (u = x + z, v = y, como as paredes do
    cidade_viaria/exportar_malha_unity) e T (frente = normal para fora, mesma regra do gerar_b)."""
    from shapely import STRtree
    pols = [l for l, _ in itens]; arv = STRtree(pols); arv_ac = STRtree(aceitos) if aceitos else None
    def altura(x, z):
        P_ = Point(x, z)
        for j in arv.query(P_.buffer(1e-4)):
            if pols[j].distance(P_) < 1e-4:
                y = plano(itens[j][1], x, z)
                if y is not None: return float(y)
        return None
    V, N, TG, UV, T = [], [], [], [], []
    for pol in G.geoms(F):
        if pol.geom_type != "Polygon" or pol.area < 1e-8: continue
        pol = orient(pol.segmentize(2.0), 1.0)   # casca anti-horária / furos horários: a peça fica à esquerda da aresta
        for anel in [pol.exterior] + list(pol.interiors):
            cs = np.array(anel.coords[:-1])
            for i in range(len(cs)):
                p0, p1 = cs[i], cs[(i + 1) % len(cs)]; d = p1 - p0; L = float(np.hypot(d[0], d[1]))
                if L < 1e-3: continue
                nx, nz = d[1] / L, -d[0] / L                      # direita da aresta = lado de fora
                px, pz = (p0[0] + p1[0]) / 2 + nx * 0.05, (p0[1] + p1[1]) / 2 + nz * 0.05
                y0, y1 = altura(p0[0], p0[1]), altura(p1[0], p1[1])
                if y0 is None or y1 is None: continue
                ye = max(y0, y1); Pf = Point(px, pz)
                if arv_ac is not None and any(aceitos[j].contains(Pf) for j in arv_ac.query(Pf)): continue   # outro piso novo ali
                hs = pis.todas(px, pz)
                if any(h >= ye - 0.02 for h in hs): continue        # piso existente da mesma altura (ou mais alto) do lado de fora
                baixo = [h for h in hs if h < ye - 0.02]
                b0 = min(max(baixo) - 0.05, y0 - 0.005) if baixo else y0 - PROF_PAREDE
                b1 = min(max(baixo) - 0.05, y1 - 0.005) if baixo else y1 - PROF_PAREDE
                k = len(V)
                for x, y, z in ((p0[0], y0, p0[1]), (p1[0], y1, p1[1]), (p1[0], b1, p1[1]), (p0[0], b0, p0[1])):
                    V.append((x, y, z)); N.append((nx, 0.0, nz)); TG.append((nz, 0.0, -nx, 1.0)); UV.append((x + z, y))
                a3, b3, c3 = np.array(V[k]), np.array(V[k + 1]), np.array(V[k + 2]); nn = np.cross(b3 - a3, c3 - a3)
                T += [(k, k + 1, k + 2), (k, k + 2, k + 3)] if nn[0] * nx + nn[2] * nz > 0 else [(k, k + 2, k + 1), (k, k + 3, k + 2)]
    return (np.array(V, dtype=np.float64).reshape(-1, 3), np.array(N).reshape(-1, 3), np.array(TG).reshape(-1, 4),
            np.array(UV).reshape(-1, 2), np.array(T, dtype=np.int64).reshape(-1, 3))

def main():
    if os.path.exists(os.path.join(G.UNITY, "..", "tools", ".PARAR_MEMORIA")): sys.exit("PARAR_MEMORIA")
    partida = {rp: md5(depois_b(rp)) for rp in (RP_CAL, RP_PRE, RP_ASF, RP_CAN, COL[RP_CAL], COL[RP_ASF])}
    ant = json.load(open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), encoding="utf-8")) if RODADA > 1 else None
    pre = ler(atual(RP_PRE)); Pp = pre["pos"].astype(np.float64); Tp = [tris_sub(pre, k) for k in range(len(pre["subs"]))]
    pis = Pisos(); print("pisos:", len(pis.T), flush=True)
    alvo = []   # (k, i)
    def plano(p, x, z):
        a, b, c = p; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
        if abs(d) < 1e-14: return None
        u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
        return a[1] + u * v0[1] + v * v1[1]
    for k, T in enumerate(Tp):
        if not len(T): continue
        up = set(map(tuple, np.vstack([G.faces(Pp, T, 1), G.faces(Pp, T, -1)]).tolist()))   # face de cima nas duas orientações
        for i, t in enumerate(T):
            if tuple(t.tolist()) not in up: continue
            p = Pp[t]; q = Polygon([(v[0], v[2]) for v in p])
            if q.area < 1e-8: continue
            # conflito pela GEOMETRIA da sobreposição (não por amostra): em cada pedaço onde um piso cobre o remendo, compara as
            # alturas no meio do pedaço — coplanar (±5 mm) ou remendo até 12 cm acima do piso
            for j in pis.indices(q.bounds):
                f = pis.T[j]; fq = Polygon([(v[0], v[2]) for v in f])
                if not fq.intersects(q): continue
                inter = fq.intersection(q)
                if inter.area < 1e-6: continue
                pt = inter.representative_point(); yr = plano(p, pt.x, pt.y); yf = plano(f, pt.x, pt.y)
                if yr is not None and yf is not None and yf - 0.005 <= yr <= yf + 0.12: alvo.append((k, i)); break
            else:
                # remendo que é o ÚNICO chão ali (encosta nos pisos só pela borda): também vira piso de verdade, se for piso
                # (até 0,5 m de altura e material de chão; parede/metal/esquadria/laje de prédio não é calçada)
                if p[:, 1].max() <= 0.5 and PRE_MAT[k] not in NAO_PISO: alvo.append((k, i))
    print("remendo em conflito:", len(alvo), flush=True)
    # camadas: remendo que fica POR BAIXO/POR CIMA de um remendo em conflito (sobreposto, até 12 cm de diferença) entra junto —
    # senão ele vira o próximo conflito quando o piso novo nascer em cima (fecho transitivo, de uma vez)
    from shapely import STRtree
    ups = []
    for k, T in enumerate(Tp):
        if not len(T): continue
        up = set(map(tuple, np.vstack([G.faces(Pp, T, 1), G.faces(Pp, T, -1)]).tolist()))   # face de cima nas duas orientações (o remendo tem cópia virada)
        ups += [(k, i) for i, t in enumerate(T) if tuple(t.tolist()) in up]
    upol = [Polygon([(v[0], v[2]) for v in Pp[Tp[k][i]]]) for k, i in ups]
    arv = STRtree(upol); pos_de = {ki: j for j, ki in enumerate(ups)}
    em = set(pos_de[ki] for ki in alvo if ki in pos_de); fila = list(em)
    while fila:
        j = fila.pop(); pj = upol[j]; yj = Pp[Tp[ups[j][0]][ups[j][1]]][:, 1]
        if pj.area < 1e-8: continue
        for q in arv.query(pj):
            if q in em or upol[q].area < 1e-8: continue
            yq = Pp[Tp[ups[q][0]][ups[q][1]]][:, 1]
            if abs(yq.mean() - yj.mean()) <= 0.12 and pj.intersection(upol[q]).area > 1e-5: em.add(q); fila.append(q)
    alvo = [ups[j] for j in em]
    print("com as camadas sobrepostas:", len(alvo), flush=True)
    # parte sem piso de cada um, agrupada por malha dona. PLANO POR PEDAÇO: cada pedaço livre fica no plano do próprio
    # triângulo de remendo (face de cima, ny > 0,9) — nenhum vértice mistura alturas de camadas/pisos diferentes, então o
    # piso novo nunca inclina. Onde há duas camadas de remendo sobrepostas, a de CIMA (a que se via) ganha e a de baixo só
    # preenche o que sobrar (sem camada dupla).
    grupos = {}; area_alvo = 0.0
    itens_alvo = []
    for k, i in alvo:
        p = Pp[Tp[k][i]]; q = Polygon([(v[0], v[2]) for v in p])
        if q.area < 1e-8: continue
        area_alvo += q.area; itens_alvo.append((float(p[:, 1].mean()), k, i, p, q))
    itens_alvo.sort(key=lambda t: -t[0])
    aceitos = []; aidx = {}
    def ja(caixa):
        x0, z0, x1, z1 = caixa; js = set()
        for gx in range(int(np.floor(x0 / 2)), int(np.floor(x1 / 2)) + 1):
            for gz in range(int(np.floor(z0 / 2)), int(np.floor(z1 / 2)) + 1): js.update(aidx.get((gx, gz), []))
        return [aceitos[j] for j in js]
    for _, k, i, p, q in itens_alvo:
        viz = [f for f in pis.poligonos(q.bounds) if f.intersects(q)]
        # diferença EXATA contra o piso vizinho (sem folga: folga vira fresta); pedaço pequeno também fica
        livre = q.difference(unary_union(viz)) if viz else q
        if livre.is_empty or livre.area < 1e-10: continue
        ja_ = [a for a in ja(livre.bounds) if a.intersects(livre)]
        if ja_: livre = livre.difference(unary_union(ja_))
        livre = unary_union([g for g in G.geoms(livre) if g.geom_type == "Polygon" and g.area > 1e-10]) if not livre.is_empty else livre
        if livre.is_empty or livre.area < 1e-10: continue
        aceitos.append(livre); j = len(aceitos) - 1
        x0, z0, x1, z1 = livre.bounds
        for gx in range(int(np.floor(x0 / 2)), int(np.floor(x1 / 2)) + 1):
            for gz in range(int(np.floor(z0 / 2)), int(np.floor(z1 / 2)) + 1): aidx.setdefault((gx, gz), []).append(j)
        grupos.setdefault(dono(k), []).append((livre, p))
    print("grupos:", {"%s#%d" % (os.path.basename(a), b): len(v) for (a, b), v in grupos.items()}, flush=True)
    out = {}; rel = {"partida_md5": partida, "remendo_alvo_tri": len(alvo), "remendo_alvo_m2": round(area_alvo, 2), "pecas": {}}
    malhas = {}
    for (rp, sub), itens in grupos.items():
        F = unary_union([l for l, _ in itens])
        V, T0, VR = [], [], []; uvm = UVM[rp]
        for livre, prem in itens:
          for pol in G.geoms(livre):
            if pol.geom_type != "Polygon": continue
            pol = orient(pol, 1.0); x0, z0, x1, z1 = pol.bounds
            xs = np.arange(np.floor(x0 / 4) * 4, x1 + 4, 4.0); zs = np.arange(np.floor(z0 / 4) * 4, z1 + 4, 4.0)
            cel = shapely.box(*np.meshgrid(xs[:-1], zs[:-1]), *np.meshgrid(xs[1:], zs[1:])).ravel(); cel = cel[shapely.intersects(cel, pol)]
            for qq in shapely.intersection(cel, pol):
                for r in G.geoms(qq):
                    if r.geom_type != "Polygon" or r.area < 1e-12: continue
                    an = [np.array(r.exterior.coords[:-1])] + [np.array(hh.coords[:-1]) for hh in r.interiors]
                    pts = np.vstack(an); fins = np.cumsum([len(a) for a in an]).astype(np.uint32)
                    tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3); b0 = len(V)
                    for x, z in pts: V.append((x, float(plano(prem, x, z)), z)); VR.append(prem)   # plano do remendo que se via ali
                    for t in tri:
                        a_, b_, c_ = pts[t[0]], pts[t[1]], pts[t[2]]
                        cr = (b_[0] - a_[0]) * (c_[1] - a_[1]) - (b_[1] - a_[1]) * (c_[0] - a_[0])
                        if abs(cr) < 1e-14: continue
                        T0.append((b0 + t[0], b0 + t[2], b0 + t[1]) if cr > 0 else (b0 + t[0], b0 + t[1], b0 + t[2]))
        V = np.array(V)
        # arredondamento float32 (passo de 0,03–0,06 mm a 500–960 m): o vértice de interseção, exato em float64, ao virar float32
        #  a) pode cair DENTRO do piso vizinho -> lasca sobreposta;
        #  b) pode cair para DENTRO da borda do triângulo de remendo original -> fresta em linha contra o que está do outro lado.
        # Esse vértice vai para o float32 vizinho (até 3 passos) que fica fora de todo piso existente E sobre/fora da borda do remendo
        # em que ele está (a borda continua fechada, como era no Preenchimento).
        V32f = V.astype(np.float32); empurrados = 0; sem_saida = []
        def c2(p, q, x, z): return (q[0] - p[0]) * (z - p[2]) - (q[2] - p[2]) * (x - p[0])
        for vi in range(len(V32f)):
            pr = VR[vi]; s = 1.0 if c2(pr[0], pr[1], pr[2][0], pr[2][2]) > 0 else -1.0
            bordas = []
            for e0, e1 in ((0, 1), (1, 2), (2, 0)):
                p, q = pr[e0], pr[e1]; L = np.hypot(q[0] - p[0], q[2] - p[2])
                if L > 0 and abs(c2(p, q, V[vi, 0], V[vi, 2])) / L < 1e-7: bordas.append((p, q))
            x, z = float(V32f[vi, 0]), float(V32f[vi, 2])
            fl = [Polygon([(v[0], v[2]) for v in pis.T[j]]) for j in pis.indices((x - 1e-3, z - 1e-3, x + 1e-3, z + 1e-3))]
            fl = [f for f in fl if f.area > 1e-12]
            def serve(cx, cz):
                if any(s * c2(p, q, cx, cz) > 0 for p, q in bordas): return False   # entrou para dentro da borda do remendo
                return not any(f.contains(Point(cx, cz)) for f in fl)
            # vértice que está na BORDA de um piso existente: o float32 escolhido é o válido mais perto dessa borda (fresta mínima)
            P64 = Point(V[vi, 0], V[vi, 2]); na_borda = [f for f in fl if f.exterior.distance(P64) < 1e-7]
            def custo(cx, cz):
                d0 = (cx - V[vi, 0]) ** 2 + (cz - V[vi, 2]) ** 2
                return (min(f.exterior.distance(Point(cx, cz)) for f in na_borda), d0) if na_borda else (0.0, d0)
            if serve(x, z) and (not na_borda or custo(x, z)[0] == 0.0): continue
            melhor = None
            for nx in range(-4, 5):
                for nz in range(-4, 5):
                    cx = np.float32(x); cz = np.float32(z)
                    for _ in range(abs(nx)): cx = np.nextafter(cx, np.float32(np.inf if nx > 0 else -np.inf))
                    for _ in range(abs(nz)): cz = np.nextafter(cz, np.float32(np.inf if nz > 0 else -np.inf))
                    if not serve(float(cx), float(cz)): continue
                    d2 = custo(float(cx), float(cz))
                    if melhor is None or d2 < melhor[0]: melhor = (d2, cx, cz)
            if melhor is not None and float(melhor[1]) == x and float(melhor[2]) == z: continue
            if melhor is not None:
                V32f[vi, 0], V32f[vi, 2] = melhor[1], melhor[2]; V[vi, 0], V[vi, 2] = float(melhor[1]), float(melhor[2]); empurrados += 1
            else: sem_saida.append((round(x, 4), round(z, 4)))
        print("vértices acertados no float32 (fora do piso vizinho, sobre/fora da borda do remendo):", empurrados, "sem saída:", len(sem_saida), sem_saida[:10], flush=True)
        V32 = V32f.astype(np.float64)
        # fora: triângulo degenerado depois do float32 (área ~0, normal sem direção) — não cobre nada e não pode ficar inclinado
        def ok32(t):
            n = np.cross(V32[t[1]] - V32[t[0]], V32[t[2]] - V32[t[0]]); L = np.linalg.norm(n)
            return L > 1e-12 and abs(n[1]) / L > 0.9
        T0 = [t for t in T0 if ok32(t)]
        # passada final, já em float32: triângulo novo cuja ÁREA sobrepõe um piso existente (a aresta cruza o vizinho por
        # arredondamento) tem os vértices reposicionados (até 4 passos de float32) até a sobreposição sumir. O piso novo nunca
        # fica por baixo/rente de outro piso — a sobreposição é recortada, não escondida.
        inc = {}
        for ti, t in enumerate(T0):
            for vi in t: inc.setdefault(int(vi), []).append(ti)
        def tri_pol(ti):
            t = T0[ti]; return Polygon([(V32f[v, 0], V32f[v, 2]) for v in t])
        def sobre(ti):
            q = tri_pol(ti)
            if q.area < 1e-14: return 0.0
            s = 0.0
            for j in pis.indices(q.bounds):
                fq = Polygon([(v[0], v[2]) for v in pis.T[j]])
                if fq.area > 1e-12 and fq.intersects(q): s += fq.intersection(q).area
            return s
        ruins = [ti for ti in range(len(T0)) if sobre(ti) > 1e-9]
        print("triângulos novos sobrepondo piso depois do float32:", len(ruins), flush=True)
        for ti in ruins:
            if sobre(ti) <= 1e-9: continue
            for vi in map(int, T0[ti]):
                x0_, z0_ = np.float32(V32f[vi, 0]), np.float32(V32f[vi, 2]); orig = (V32f[vi, 0], V32f[vi, 2])
                melhor = (sum(sobre(t2) for t2 in inc[vi]), 0.0, x0_, z0_)
                for nx in range(-4, 5):
                    for nz in range(-4, 5):
                        cx, cz = x0_, z0_
                        for _ in range(abs(nx)): cx = np.nextafter(cx, np.float32(np.inf if nx > 0 else -np.inf))
                        for _ in range(abs(nz)): cz = np.nextafter(cz, np.float32(np.inf if nz > 0 else -np.inf))
                        V32f[vi, 0], V32f[vi, 2] = cx, cz
                        c = (sum(sobre(t2) for t2 in inc[vi]), (float(cx) - float(x0_)) ** 2 + (float(cz) - float(z0_)) ** 2, cx, cz)
                        if c[:2] < melhor[:2]: melhor = c
                V32f[vi, 0], V32f[vi, 2] = melhor[2], melhor[3]; V[vi, 0], V[vi, 2] = float(melhor[2]), float(melhor[3])
                if sobre(ti) <= 1e-9: break
        resto = [ti for ti in ruins if sobre(ti) > 1e-9]
        print("  depois do acerto:", len(resto), [(round(float(tri_pol(t).centroid.x), 2), round(float(tri_pol(t).centroid.y), 2), "%.1e" % sobre(t)) for t in resto[:10]], flush=True)
        V32 = V32f.astype(np.float64); T0 = [t for t in T0 if ok32(t)]
        malhas.setdefault(rp, []).append((sub, V, np.array(T0, dtype=np.int64), uvm))
        # 01/12/2026 (bug 5, "meio-fio sem lateral"): o piso novo era só TOPO (0,03–0,49 m) — onde a borda dele não encosta em outro
        # piso da mesma altura dava para ver por baixo. Parede no contorno da peça INTEIRA (a união, não as células de 4 m: onde a
        # grade corta a peça é o meio do piso; onde a peça termina, a parede fecha a ponta), face para FORA, até o piso mais alto
        # que houver embaixo do lado de fora - 5 cm (sem piso: PROF_PAREDE abaixo do topo). Vai na submalha da guia da malha dona
        # (Calcadas_t18: 4; Canteiros_centrais: 1), UV como as paredes do cidade_viaria (u = x + z, v = y). Asfalto não ganha parede
        # (rua no nível do chão). A colisão não muda (a guia não tem colisão própria).
        sub_par = SUB_PAREDE.get(rp)
        if sub_par is not None:
            Vw, Nw, TGw, UVw, Tw = paredes_c(F, itens, pis, aceitos, plano)
            if len(Tw): malhas[rp].append((sub_par, Vw, Tw, uvm, Nw, TGw, UVw)); rel.setdefault("paredes", {})["%s#%d" % (os.path.basename(rp), sub_par)] = len(Tw)
        rel["pecas"]["%s#%d" % (os.path.basename(rp), sub)] = dict(area_m2=round(F.area, 2), tri=len(T0), y=[round(float(V[:, 1].min()), 3), round(float(V[:, 1].max()), 3)] if len(V) else None)
    # grava: malha dona (+ colisão) com os triângulos novos acrescentados
    for rp, lst in malhas.items():
        for alvo_rp in [rp] + ([COL[rp]] if rp in COL else []):
            m = ler(atual(alvo_rp)); txt = m["txt"]
            ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", txt)]
            f = np.frombuffer(m["raw"].tobytes(), np.float32).reshape(m["nv"], m["stride"] // 4).astype(np.float64)
            def canal(i, dim):
                s_, off, fmt, d = ch[i] if i < len(ch) else (0, 0, 0, 0)
                return f[:, off // 4: off // 4 + d] if d else np.zeros((m["nv"], dim))
            Vs = [canal(0, 3)]; Ns = [canal(1, 3) if ch[1][3] else np.tile([0, 1, 0], (m["nv"], 1))]
            Ts = [canal(2, 4) if ch[2][3] else np.tile([1, 0, 0, -1], (m["nv"], 1))]; Us = [canal(4, 2)[:, :2] if len(ch) > 4 and ch[4][3] else np.zeros((m["nv"], 2))]
            subs = [list(tris_sub(m, k).reshape(-1, 3) - m["subs"][k]["baseVertex"] + m["subs"][k]["baseVertex"]) for k in range(len(m["subs"]))]
            nv = m["nv"]
            for item in lst:
                sub, V, T0, uvm = item[:4]
                if len(item) > 4:   # parede: normal/tangente/UV próprios; só no visual (a colisão fica como estava)
                    if alvo_rp != rp: continue
                    Vs.append(V); Ns.append(item[4]); Ts.append(item[5]); Us.append(item[6])
                else:
                    Vs.append(V); Ns.append(np.tile([0, 1, 0], (len(V), 1))); Ts.append(np.tile([1, 0, 0, -1], (len(V), 1))); Us.append(np.c_[uvm * V[:, 0], uvm * V[:, 2]])
                k = sub if sub < len(subs) else 0
                subs[k] = list(subs[k]) + [tuple(t + nv) for t in T0]; nv += len(V)
            out[alvo_rp] = G.escrever(txt, np.vstack(Vs), np.vstack(Ns), np.vstack(Ts), np.vstack(Us), subs)
    # Preenchimento: sai todo remendo em conflito
    tira = {}
    for k, i in alvo: tira.setdefault(k, set()).add(i)
    subs_p = [np.array([t for i, t in enumerate(Tp[k]) if i not in tira.get(k, set())]).reshape(-1) - pre["subs"][k]["baseVertex"] if len(Tp[k]) else np.zeros(0, np.int64) for k in range(len(Tp))]
    out[RP_PRE] = regravar_indices(pre, subs_p)
    os.makedirs(os.path.join(AQUI, "novos_c"), exist_ok=True); arqs = {}
    for rp, txt in out.items():
        dst = os.path.join(AQUI, "novos_c", rp.replace("/", "__")); open(dst, "w", encoding="utf-8", newline="\n").write(txt)
        arqs[rp] = dict(novo=os.path.basename(dst), md5_partida_c=md5(depois_b(rp)), md5_partida_original=(ARQ_B[rp]["md5_partida"] if rp in ARQ_B else md5(os.path.join(G.UNITY, rp))),
                        md5_novo=md5(dst))
    if ant:
        for rp, e in ant["arquivos"].items():
            if rp not in arqs: arqs[rp] = e
        rel["rodadas_anteriores"] = ant.get("rodadas_anteriores", []) + [{k: ant[k] for k in ("remendo_alvo_tri", "remendo_alvo_m2", "pecas", "preench_sai")}]
    rel["rodada"] = RODADA
    rel["arquivos"] = arqs; rel["preench_sai"] = {str(k): len(v) for k, v in tira.items()}
    json.dump(rel, open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print(json.dumps({k: v for k, v in rel.items() if k != "arquivos"}, indent=1, ensure_ascii=False))

if __name__ == "__main__":
    main()
