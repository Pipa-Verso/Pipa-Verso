# I07b (30/11/2026) — GERADOR das calçadas/pisos remendados do mapa como peças contínuas (mesmo método do i07).
# Pedido do Eduardo: "não quero NADA remendado nesse jogo". Lista medida no i07 (mesmo_defeito.txt).
#
# Para cada LUGAR (dono + membros):
#   - pegada = faces de cima (frente para cima) do dono + membros + as CÉLULAS de 4 m da MalhaViaria/Calcadas encostadas nele
#     (até 6 m; célula inteira, na mesma grade de 4 m do cidade_viaria.py, para a borda com a Calcadas que fica cair em aresta
#     dela, sem vértice em T); fresta fechada (8 cm); recorta onde avançaria sobre Calcadas que fica, outro lugar ou outro piso.
#   - altura = a do piso que se via em cada ponto (face de cima mais alta entre dono/membros/Calcadas absorvida); na fresta,
#     média 1/d² dos vértices vizinhos. Degrau de 1–3 cm entre pisos vira rampa dentro de uma célula de 4 m (≤ 0,75 %).
#   - face de cima em células de 4 m; normal para cima (os pisos do Parque/Arena tinham normal para baixo: escuros);
#     UV do mundo, um material só (o do dono); Rua_Calcada = 0,5/m, igual à Calcadas → sem emenda de ladrilho.
#   - meio-fio: a guia da rua da Calcadas que fica na borda FICA; parede nova (até −0,08) só no resto da borda.
#   - a malha do dono é regravada (visual e colisão própria); membros ficam com 0 triângulo no visual (a colisão deles fica);
#     da Calcadas_t18 saem os triângulos absorvidos e as paredes de dentro; do Preenchimento_frestas saem os triângulos
#     inteiros debaixo de uma peça.
# Modo "fresta" (Encosto, ruas R2 da Vila, Rua_local): relevo próprio (rampa/escada) — os triângulos do dono ficam como estão e
# só a fresta entre ele e a Calcadas ganha triângulos (vértices exatos dos dois lados).
# Depois: os remendos do Preenchimento que ficam coplanares (±5 mm) ou acima de qualquer piso visível SAEM quando o chão
# continua coberto sem eles (piso ou outro remendo); nenhum vértice muda de altura.
# Saída: novos/<arquivo>.asset (só os que mudam), novos/relatorio.json. Não grava em Assets (quem grava é o aplicar_b.py).
import os, re, sys, json, hashlib, pickle, glob
import numpy as np
import mapbox_earcut as earcut
import shapely
from shapely.geometry import Polygon, Point, LineString, MultiPolygon
from shapely.geometry.polygon import orient
from shapely.ops import unary_union
from shapely import STRtree, prepared
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.join(AQUI, "..", "i07_calcada"); sys.path.insert(0, I07)
from malha_unity import ler, regravar_indices
from analisar import tris_sub
from mundo import GO, TR, MF, MR, mundo, caminho
UNITY = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "PipaVerse-Unity63"))
A = os.path.join(UNITY, "Assets", "PipaVerse") + "/"
CENA = os.path.join(A, "Cenas", "ReeloCity.unity")
CEL, CAP, FECHO, Y_BASE = 4.0, 6.0, 0.08, -0.08
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
mapa = pickle.load(open(os.path.join(I07, "guids.pkl"), "rb"))
go_tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
por_caminho = {caminho(k): t["go"] for k, t in TR.items() if not t["stripped"]}

LUGARES = [   # (nome, dono, membros, modo)
    # 02/12/2026 item 04: Bairro_Parque/Calcada_interna e Bairro_Parque/Piso_quarteiroes foram APAGADOS do mapa (faixa azul);
    # não entram mais aqui (não recriar).
    ("Arena_fora", "Bairro_Arena/Calcada_externa.001", [], "pecas"),
    ("Arena_dentro", "Bairro_Arena/Calcada_interna.001", [], "pecas"),
] + [("Centro_quadra_%d" % n, "Bairro_Centro/Calcada_quadra_%d" % n, [], "pecas")
     for n in (3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 20, 21, 22, 23, 25, 26)] + [
    ("Encosto", "MalhaViaria/Calcada_encosto_T1", [], "fresta"),
] + [("Vila_R2_%s_%s" % (r, l), "MalhaViaria/R2_Meiofio_Vila/%s/%s_%s_Rua_Calcada" % (r, r, l), [], "fresta")
     for r in ("R2_SUL_04", "R2_SUL_05", "R2_SUL_07", "R2_NORTE_00") for l in ("L0", "L1", "L2")] + [
    ("Rua_local_%d" % n, "MalhaViaria/Calcada_Rua_local_%d" % n, [], "fresta") for n in (4, 5, 6)]

S = open(CENA, encoding="utf-8").read()
def componentes(go):
    m = re.search(r"--- !u!1 &" + go + r"\nGameObject:\n", S); blk = S[m.start():m.start() + 800]
    out = {}
    for cid in re.findall(r"component: \{fileID: (\d+)\}", blk):
        k = re.search(r"--- !u!(\d+) &" + cid + r"\n(\w+):", S)
        if k.group(2) == "MeshCollider":
            mm = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)", S[k.start():k.start() + 1200])
            if mm: out.setdefault("col", []).append(mm.groups())
    return out
def usos(fid, guid):  # quantas vezes a cena usa esta malha (fileID + guid)
    return len(re.findall(r"\{fileID: %s, guid: %s, type: [23]\}" % (re.escape(fid), guid), S))

# ---------------------------------------------------------------- leitura de malha dentro de arquivo de várias malhas
def docs(caminho_):
    txt = open(caminho_, encoding="utf-8").read()
    partes = re.split(r"(\n--- !u!43 &-?\d+\n)", txt)
    return txt, partes
def ler_doc(caminho_, fid):
    txt, partes = docs(caminho_)
    if fid == "4300000" and len(partes) == 1: return ler(caminho_), None
    for i in range(1, len(partes), 2):
        if partes[i].strip().endswith("&" + fid):
            tmp = os.path.join(AQUI, "_tmp.asset"); open(tmp, "w", encoding="utf-8", newline="\n").write("%YAML 1.1" + partes[i] + partes[i + 1])
            m = ler(tmp); os.remove(tmp); return m, (partes, i)
    return ler(caminho_), None

def pos_mundo(go, m):
    P, R, Sc = mundo(go_tr[go])
    if tuple(np.round(R, 6)) not in ((0, 0, 0, 1), (0.0, 0.0, 0.0, 1.0)): raise SystemExit("rotação no objeto: " + caminho(go_tr[go]))
    return m["pos"].astype(np.float64) * np.array(Sc) + np.array(P), np.array(P), np.array(Sc)

def faces(P, T, sentido=1):
    if not len(T): return T
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; n = np.cross(b - a, c - a); L = np.linalg.norm(n, axis=1) + 1e-15
    return T[(sentido * n[:, 1] / L > 0.9) & (L > 2e-7)]
def tri2d(p): return Polygon([(p[0][0], p[0][2]), (p[1][0], p[1][2]), (p[2][0], p[2][2])])
def geoms(g): return [] if g.is_empty else (list(g.geoms) if hasattr(g, "geoms") else [g])

class Alturas:
    """altura do piso que se via: face de cima mais alta que cobre o ponto; senão, 1/d² dos 6 vértices mais perto"""
    def __init__(self, tris, piso_min=None):  # tris: lista de arrays (n,3,3)
        self.T = np.vstack(tris) if tris else np.zeros((0, 3, 3))
        if piso_min is not None and len(self.T): self.T = self.T[self.T[:, :, 1].max(1) >= piso_min]   # fundo de malha "virada" (−0,05) não é piso
        self.arv = STRtree([tri2d(t) for t in self.T])
        self.V = self.T.reshape(-1, 3)
    def __call__(self, x, z):
        best = None
        for j in self.arv.query(Point(x, z)):
            a, b, c = self.T[j]; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
            if abs(d) < 1e-14: continue
            u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
            if u >= -1e-7 and v >= -1e-7 and u + v <= 1 + 1e-7:
                y = a[1] + u * v0[1] + v * v1[1]; best = y if best is None or y > best else best
        if best is not None: return float(best)
        # fora de face (fresta ou borda): a camada de CIMA mais perto — maior altura dos vértices a até 0,3 m (malha "virada" tem o
        # fundo no mesmo x,z do topo; média pegava o fundo e fazia triângulo em pé)
        d2 = (self.V[:, 0] - x) ** 2 + (self.V[:, 2] - z) ** 2
        perto = d2 <= 0.09
        if perto.any(): return float(self.V[perto, 1].max())
        k = np.argsort(d2)[:6]; return float(self.V[k, 1].max())

def escrever(txt, V, N, TG, UV, subs):
    """regrava o Mesh (YAML) com o layout de canais DELE (float32): pos, normal, tangente, cor, uv0..; submalhas na ordem."""
    ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", txt)]
    nv = len(V); cols = []; stride = 0
    for i, (s, off, fmt, dim) in enumerate(ch):
        if dim == 0: continue
        if fmt != 0 or s != 0: raise SystemExit("layout não float32/stream 0: " + str(ch))
        stride = max(stride, off + 4 * dim)
    buf = np.zeros((nv, stride // 4), np.float32)
    for i, (s, off, fmt, dim) in enumerate(ch):
        if dim == 0: continue
        src = {0: V, 1: N, 2: TG, 3: np.ones((nv, 4))}.get(i, np.hstack([UV, np.zeros((nv, 2))]) if i >= 4 else None)
        buf[:, off // 4: off // 4 + dim] = np.asarray(src)[:, :dim]
    fmt_i = 1 if nv > 65535 else 0; dt = np.uint32 if fmt_i else np.uint16; tam = 4 if fmt_i else 2
    sm = ""; fb = 0; ib = b""
    for T in subs:
        T = np.asarray(T, dtype=np.int64).reshape(-1, 3)
        if len(T): u = np.unique(T); c = (V[u].min(0) + V[u].max(0)) / 2; e = (V[u].max(0) - V[u].min(0)) / 2; fv, vc = int(u.min()), int(u.max() - u.min() + 1)
        else: c = e = np.zeros(3); fv = vc = 0
        sm += ("  - serializedVersion: 2\n    firstByte: %d\n    indexCount: %d\n    topology: 0\n    baseVertex: 0\n    firstVertex: %d\n"
               "    vertexCount: %d\n    localAABB:\n      m_Center: {x: %.9g, y: %.9g, z: %.9g}\n      m_Extent: {x: %.9g, y: %.9g, z: %.9g}\n") % (
               fb, T.size, fv, vc, c[0], c[1], c[2], e[0], e[1], e[2])
        ib += T.astype(dt).tobytes(); fb += T.size * tam
    c = (V.min(0) + V.max(0)) / 2 if nv else np.zeros(3); e = (V.max(0) - V.min(0)) / 2 if nv else np.zeros(3)
    txt = re.sub(r"  m_SubMeshes:\n(?:  - serializedVersion: 2\n(?:    .*\n)+?      m_Extent: \{[^}]*\}\n)+", lambda _: "  m_SubMeshes:\n" + sm, txt, count=1)
    txt = re.sub(r"^  m_IndexFormat: \d+$", "  m_IndexFormat: %d" % fmt_i, txt, count=1, flags=re.M)
    txt = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + ib.hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_VertexCount: \d+$", "    m_VertexCount: %d" % nv, txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_DataSize: \d+$", "    m_DataSize: %d" % buf.nbytes, txt, count=1, flags=re.M)
    txt = re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + buf.tobytes().hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"(  m_LocalAABB:\n    m_Center: )\{[^}]*\}(\n    m_Extent: )\{[^}]*\}",
                 lambda m: m.group(1) + "{x: %.9g, y: %.9g, z: %.9g}" % tuple(c) + m.group(2) + "{x: %.9g, y: %.9g, z: %.9g}" % tuple(e), txt, count=1)
    return txt

def uv_por_metro(m, P, T):
    ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", m["txt"])]
    off = ch[4][1]; f = np.frombuffer(m["raw"].tobytes(), np.float32).reshape(m["nv"], m["stride"] // 4); U = f[:, off // 4: off // 4 + 2]
    d = []
    for t in T[:300]:
        A_ = np.linalg.norm(np.cross(P[t[1]] - P[t[0]], P[t[2]] - P[t[0]])) / 2
        ua, ub, uc = U[t]; Au = abs((ub[0] - ua[0]) * (uc[1] - ua[1]) - (uc[0] - ua[0]) * (ub[1] - ua[1])) / 2
        if A_ > 1e-4: d.append(np.sqrt(Au / A_))
    return float(np.median(d)) if d else 0.5

_G = None
POL = {}
OUTROS_OBJ = set()
OUTROS_ALL = []
def _indice_guid():
    global _G
    if _G is None:
        _G = {}
        for d, _, fs in os.walk(os.path.join(UNITY, "Assets")):
            if "Setores" in d or "PisosCelula" in d or "ColisorSo" in d: continue
            for f in fs:
                if f.endswith(".meta") and (f.endswith(".mat.meta") or f.endswith(".asset.meta")):
                    try: g = re.search(r"guid: (\w+)", open(os.path.join(d, f), encoding="utf-8", errors="ignore").read(300)).group(1)
                    except Exception: continue
                    _G[g] = os.path.join(d, f[:-5])
    return _G
def achar_guid(guid): return _indice_guid().get(guid)
def nome_mat(guid):
    p = achar_guid(guid); return os.path.basename(p)[:-4] if p else guid

def main():
    if os.path.exists(os.path.join(UNITY, "..", "tools", ".PARAR_MEMORIA")): sys.exit("PARAR_MEMORIA: não rodo")
    ARQ_CAL = mapa["5dca9923dfc9bdd49916e7b28916a175"]; ARQ_PRE = mapa["5d6ff9339af4b7c42a7567a5c0678aba"]
    partida = {}
    cal = ler(ARQ_CAL); Pc = cal["pos"].astype(np.float64); Tc = [tris_sub(cal, k) for k in range(len(cal["subs"]))]
    pre = ler(ARQ_PRE); Pp = pre["pos"].astype(np.float64); Tp = [tris_sub(pre, k) for k in range(len(pre["subs"]))]
    partida[ARQ_CAL] = md5(ARQ_CAL); partida[ARQ_PRE] = md5(ARQ_PRE)
    # topo da Calcadas (subs 0–3) com índice global
    ctop = []
    for k in range(4):
        for i, t in enumerate(Tc[k]):
            a, b, c = Pc[t]; n = np.cross(b - a, c - a); L = np.linalg.norm(n)
            if L > 2e-7 and n[1] / L > 0.9: ctop.append((k, i))
    ctop = np.array(ctop); cpos = np.array([Pc[Tc[k][i]] for k, i in ctop]); ccent = cpos.mean(1)
    ccel = np.floor(ccent[:, [0, 2]] / CEL).astype(int)
    cpols = [tri2d(p) for p in cpos]; carv = STRtree(cpols)
    # ------------------------------------------------ 1) lugares: pegadas dos donos/membros
    L_ = []
    for nome, dono, membros, modo in LUGARES:
        gd = por_caminho.get("ReeloCityBairros/" + dono)
        if gd is None: print("SEM OBJETO:", dono); continue
        itens = []
        for cam in [dono] + membros:
            g = por_caminho.get("ReeloCityBairros/" + cam)
            if g is None or g not in MF: print("SEM MALHA:", cam); continue
            fid, guid = MF[g]; arq = mapa[guid]; m, doc = ler_doc(arq, fid)
            Pw, off, sc = pos_mundo(g, m); T = np.vstack([tris_sub(m, k) for k in range(len(m["subs"])) if len(tris_sub(m, k))]) if m["subs"] else np.zeros((0, 3), int)
            up = faces(Pw, T, 1); dn = faces(Pw, T, -1)
            # piso de normal para baixo (Parque): é piso também (a face de cima dele é a de baixo virada)
            # piso de malha "virada" (Parque: topo com normal para baixo; Arena: topo 0,15 para baixo e fundo −0,05 para cima):
            # entram as duas, e a altura é sempre a da face MAIS ALTA no ponto (Alturas)
            topo = up if modo == "fresta" else (np.vstack([up, dn]) if len(up) and len(dn) else (up if len(up) else dn))
            itens.append(dict(cam=cam, go=g, fid=fid, guid=guid, arq=arq, m=m, P=Pw, off=off, sc=sc, topo=topo, todos=T))
        pg = unary_union([tri2d(it["P"][t]) for it in itens for t in it["topo"]]).buffer(0)
        L_.append(dict(nome=nome, modo=modo, itens=itens, pegada=pg))
    print("lugares lidos:", len(L_), flush=True)
    # ------------------------------------------------ 2) células da Calcadas: para o lugar "pecas" mais perto (≤ CAP)
    dono_cel = {}
    cel_tris = {}
    for j, key in enumerate(map(tuple, ccel)): cel_tris.setdefault(key, []).append(j)
    for li, lug in enumerate(L_):
        if lug["modo"] != "pecas": continue
        pg = lug["pegada"]; pp = prepared.prep(pg.buffer(CAP))
        for j in carv.query(pg.buffer(CAP)):
            if not pp.intersects(cpols[j]): continue
            d = pg.distance(cpols[j]); key = tuple(ccel[j])
            if key not in dono_cel or d < dono_cel[key][1]: dono_cel[key] = (li, d)
    absorv = {li: [] for li in range(len(L_))}
    for key, (li, d) in dono_cel.items(): absorv[li] += cel_tris[key]
    tirar_c = set(j for v in absorv.values() for j in v)
    resto_c = [j for j in range(len(ctop)) if j not in tirar_c]
    resto_pols = [cpols[j] for j in resto_c]; resto_arv = STRtree(resto_pols)
    # outros pisos que a peça não pode cobrir: TODO objeto de chão ativo da cena (malha .asset, faces de cima entre −0,06 e 0,5,
    # perto das peças), menos Calcadas, Preenchimento, gramado e os donos/membros de peça. Pisos de bairro (praças da Arena,
    # pisos de loja), lotes, praças, canteiros, asfalto, Encosto, ruas R2, Rua_local.
    eu = set()
    for lug in L_:
        if lug["modo"] == "pecas":
            for it in lug["itens"]: eu.add((it["arq"], it["fid"]))
    caixa_tudo = unary_union([lug["pegada"] for lug in L_]).buffer(CAP + 2).bounds
    NAO = re.compile(r"(?i)^(?:predio|casa_|casas|arvore|palmeira|poste|fio|banco|lixeira|placa|telha|janela|porta|parede|muro|cerca|grade|vaso|planta|mural|arquibancada|escada|corrimao|luz|lamp|carro|onibus|telhado|beiral|letreiro|toldo|neon|pipa|fachada|corpo)")   # só pelo começo do nome (Lotes_predios_removidos é piso)
    outros, outros_T, docs_cache = [], [], {}
    for g, (fid, guid) in MF.items():
        if g not in go_tr or GO.get(g, {}).get("ativo") == "0" or NAO.match(GO.get(g, {}).get("nome", "")): continue
        arq = mapa.get(guid) or achar_guid(guid)
        if not arq or not arq.endswith(".asset") or guid in ("5dca9923dfc9bdd49916e7b28916a175", "5d6ff9339af4b7c42a7567a5c0678aba") or "Chao_grama" in arq or (arq, fid) in eu: continue
        Pw0, R0, S0 = mundo(go_tr[g])
        if os.path.getsize(arq) > 60e6: continue
        try: m, _ = ler_doc(arq, fid)
        except Exception: continue
        if m["nv"] == 0 or not m["subs"]: continue
        try: Pm, _, _ = pos_mundo(g, m)
        except SystemExit: continue
        if Pm[:, 1].min() > 0.5: continue   # (sem corte por altura total: quarteirão com prédio também tem piso)
        perto_pecas = not (Pm[:, 0].max() < caixa_tudo[0] or Pm[:, 0].min() > caixa_tudo[2] or Pm[:, 2].max() < caixa_tudo[1] or Pm[:, 2].min() > caixa_tudo[3])
        for k in range(len(m["subs"])):
            T = tris_sub(m, k)
            if not len(T): continue
            for t in np.vstack([faces(Pm, T, 1), faces(Pm, T, -1)]):
                p = Pm[t]
                if -0.06 <= p[:, 1].max() <= 0.5:
                    OUTROS_ALL.append(p)                                   # mapa inteiro (para baixar remendo)
                    if perto_pecas: outros.append(tri2d(p)); outros_T.append(p); OUTROS_OBJ.add((os.path.relpath(arq, UNITY).replace("\\", "/"), fid))
    print("outros pisos (triângulos):", len(outros), flush=True)
    outros_arv = STRtree(outros)
    # ---------- 2b) pegada de cada peça (passo 1) e as LASCAS que sobrariam entre peças/pisos (passo 2)
    FPRE, CLIP = {}, []
    Fs_pre = []
    for li, lug in enumerate(L_):
        if lug["modo"] != "pecas": continue
        itens = lug["itens"]; Fs = Fs_pre
        absor = absorv[li]
        F = unary_union([lug["pegada"]] + [cpols[j] for j in absor])
        F = F.buffer(FECHO, join_style="mitre").buffer(-FECHO, join_style="mitre")
        viz = [resto_pols[j] for j in resto_arv.query(F.buffer(0.1))]
        if viz: F = F.difference(unary_union(viz))
        for G in Fs: F = F.difference(G)
        # recorta onde outro piso fica na mesma altura (±5 mm) ou acima da peça: lá vale o outro piso (praça, lote, loja)
        fontes0 = [it["P"][it["topo"]] for it in itens] + ([cpos[absor]] if absor else [])
        alt0 = Alturas(fontes0, piso_min=0.05)
        ov = []
        for j in outros_arv.query(F):
            p = outros_T[j]; c = p.mean(0)
            if p[:, 1].max() >= alt0(c[0], c[2]) - 0.006: ov.append(outros[j])   # 1 mm além da tolerância de coplanar
        if ov: CLIP.append(unary_union(ov).buffer(0)); F = F.difference(CLIP[-1])
        F = unary_union([g for g in geoms(F) if g.geom_type == "Polygon" and g.area > 1e-4]).simplify(0.0005)   # pedaço pequeno também (senão abre buraco)

        FPRE[li] = F; Fs_pre.append(F)
    # o que saía (pegadas dos donos/membros + Calcadas absorvida) e não ficou coberto por peça, Calcadas que fica ou outro piso
    saiu = unary_union([L_[li]["pegada"] for li in FPRE] + [cpols[j] for li in FPRE for j in absorv[li]]).buffer(0)
    cob = unary_union(list(FPRE.values()) + CLIP + [resto_pols[j] for j in resto_arv.query(saiu)]).buffer(0)
    lascas = [g for g in geoms(saiu.difference(cob)) if g.geom_type == "Polygon" and g.area > 1e-7]
    n_lasca = 0; a_lasca = 0.0
    for g in lascas:
        li = min(FPRE, key=lambda k: FPRE[k].distance(g))
        if FPRE[li].distance(g) <= 0.25:
            FPRE[li] = unary_union([FPRE[li], g]).buffer(0); n_lasca += 1; a_lasca += g.area
    print("lascas incorporadas:", n_lasca, "%.4f m²" % a_lasca, flush=True)
    # remendo (Preenchimento) que atravessa a borda de uma peça na altura de calçada (0,08–0,20): a peça cobre a área dele
    # inteira (fica rente, sem degrau nem vala) e ele sai no passo 4. Não avança sobre Calcadas que fica nem outro piso.
    n_rem = 0; a_rem = 0.0
    for li in list(FPRE):
        F = FPRE[li]; pF = prepared.prep(F); add = []
        for k, T in enumerate(Tp):
            if not len(T): continue
            up = faces(Pp, T, 1)
            if not len(up): continue
            c = Pp[up].mean(1); bx = F.bounds
            s_ = (c[:, 0] > bx[0] - 2) & (c[:, 0] < bx[2] + 2) & (c[:, 2] > bx[1] - 2) & (c[:, 2] < bx[3] + 2)
            for t in up[s_]:
                p = Pp[t]
                if not (0.08 <= p[:, 1].max() <= 0.20): continue
                q = tri2d(p)
                if q.area < 1e-6 or not pF.intersects(q) or pF.contains(q): continue
                if q.intersection(F).area < 1e-5: continue
                add.append(q)
        if add:
            A_ = unary_union(add).difference(F)
            viz = [resto_pols[j] for j in resto_arv.query(A_)]
            if viz: A_ = A_.difference(unary_union(viz))
            if CLIP: A_ = A_.difference(unary_union([cc for cc in CLIP if cc.intersects(A_)])) if any(cc.intersects(A_) for cc in CLIP) else A_
            for lj in FPRE:
                if lj != li: A_ = A_.difference(FPRE[lj])
            ov2 = [outros[j] for j in outros_arv.query(A_) if outros_T[j][:, 1].max() >= 0.08]   # outro piso na altura de calçada: fica ele
            if ov2: A_ = A_.difference(unary_union(ov2).buffer(0))
            if not A_.is_empty:
                FPRE[li] = unary_union([F, A_]).buffer(0); n_rem += len(add); a_rem += A_.area
    print("remendos na borda incorporados:", n_rem, "%.3f m²" % a_rem, flush=True)
    rel = {"lugares": {}}
    global POL
    LASCAS = (n_lasca, a_lasca, n_rem, a_rem)
    novos = {}          # arquivo -> texto
    Fs = []; Fpec = []; PECAS = []
    sai_paredes = set()
    for li, lug in enumerate(L_):
        itens = lug["itens"]; dono = itens[0]; print("lugar", lug["nome"], flush=True)
        if lug["modo"] == "pecas":
            absor = absorv[li]; F = FPRE[li]
            Fs.append(F); Fpec.append(F); POL[lug["nome"]] = F.wkt
            # alturas: o que se via
            fontes = [it["P"][it["topo"]] for it in itens] + [cpos[absor]] if absor else [it["P"][it["topo"]] for it in itens]
            alt = Alturas(fontes, piso_min=0.05)
            # paredes da Calcadas: dentro saem, na borda ficam (guia da rua)
            fica_b = []
            Fb = F.boundary
            for i, t in enumerate(Tc[4]):
                p = Pc[t]; n = np.cross(p[1] - p[0], p[2] - p[0]); Ln = np.linalg.norm(n)
                if Ln < 1e-9 or abs(n[1]) / Ln > 0.2: continue
                tp = p[p[:, 1] > p[:, 1].min() + 0.03]
                if len(tp) < 2: continue
                mm_ = Point(tp[:, [0, 2]].mean(0))
                if not F.buffer(0.01).contains(mm_): continue
                if Fb.distance(mm_) > 0.02: sai_paredes.add(i)
                else: fica_b.append(LineString([(tp[0][0], tp[0][2]), (tp[1][0], tp[1][2])]))
            guia = unary_union(fica_b).buffer(0.02) if fica_b else Polygon()
            # material e UV do dono
            mats = [x[1] for x in MR[dono["go"]]]
            # submalha com mais área de piso (cima ou baixo)
            areas = []
            for k in range(len(dono["m"]["subs"])):
                T = tris_sub(dono["m"], k)
                areas.append(sum(abs(np.cross(dono["P"][t[1]] - dono["P"][t[0]], dono["P"][t[2]] - dono["P"][t[0]])[1]) / 2 for t in T) if len(T) else 0)
            # 02/12/2026 item 04: o topo NUNCA vai para o slot do Rua_Calcada_Centro (o "chão azul" tirado no T06b de 26/11;
            # o 7b o recolocou em 14 calçadas do Centro). Esse slot conta como área zero.
            AZUL_T06B = "77d321d7ff00ad4468ced77e2c5bc7ea"
            areas = [0 if (k < len(mats) and mats[k] == AZUL_T06B) else a for k, a in enumerate(areas)]
            sub_topo = int(np.argmax(areas))
            sub_par = 1 - sub_topo if len(dono["m"]["subs"]) == 2 else sub_topo
            if sub_par < len(mats) and mats[sub_par] == AZUL_T06B: sub_par = sub_topo   # item 04: parede também nunca azul
            mat_topo = nome_mat(mats[sub_topo]) if sub_topo < len(mats) else "?"
            uvm = 0.5 if mat_topo == "Rua_Calcada" else uv_por_metro(dono["m"], dono["P"], dono["topo"])
            # malha
            V, N, TG, UV, T0, T1 = [], [], [], [], [], []
            # 06/12/2026 item 5 (espinhos da Arena): anel interno < 5 m² que nenhum piso com topo >= 0,10 m cobre (> 50 %) é sobra de
            # recorte (grade de 0,25 m do Preenchimento), não vão de projeto: a peça o TAMPA. O contorno externo não muda.
            def _tampar(pg):
                fica_h = []
                for h in pg.interiors:
                    hp = Polygon(h)
                    if hp.area < 5.0:
                        cob = sum(outros[j].intersection(hp).area for j in outros_arv.query(hp) if outros_T[j][:, 1].max() >= 0.10)
                        if cob <= 0.5 * hp.area: continue
                    fica_h.append(h)
                return Polygon(pg.exterior, fica_h)
            F = unary_union([_tampar(g) for g in geoms(F) if g.geom_type == "Polygon"])
            for p in geoms(F):
                p = orient(p, sign=1.0); x0, z0, x1, z1 = p.bounds
                xs = np.arange(np.floor(x0 / CEL) * CEL, x1 + CEL, CEL); zs = np.arange(np.floor(z0 / CEL) * CEL, z1 + CEL, CEL)
                cel = shapely.box(*np.meshgrid(xs[:-1], zs[:-1]), *np.meshgrid(xs[1:], zs[1:])).ravel(); cel = cel[shapely.intersects(cel, p)]
                for q in shapely.intersection(cel, p):
                    for r in geoms(q):
                        if r.geom_type != "Polygon" or r.area < 1e-6: continue
                        an = [np.array(r.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in r.interiors]
                        pts = np.vstack(an); fins = np.cumsum([len(x) for x in an]).astype(np.uint32)
                        tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3); b0 = len(V)
                        for x, z in pts: V.append((x, alt(x, z), z)); N.append((0, 1, 0)); TG.append((1, 0, 0, -1)); UV.append((uvm * x, uvm * z))
                        for t in tri:
                            a_, b_, c_ = pts[t[0]], pts[t[1]], pts[t[2]]
                            cr = (b_[0] - a_[0]) * (c_[1] - a_[1]) - (b_[1] - a_[1]) * (c_[0] - a_[0])
                            if abs(cr) < 1e-6: continue
                            T0.append((b0 + t[0], b0 + t[2], b0 + t[1]) if cr > 0 else (b0 + t[0], b0 + t[1], b0 + t[2]))
                # 06/12/2026 item 5: parede (saia até Y_BASE) SÓ no anel externo; anel interno (vão que ficou, coberto por outro piso)
                # nunca ganha parede virada para dentro da calçada
                for anel in [np.array(p.exterior.coords[:-1])]:
                    for i in range(len(anel)):
                        p0, p1 = anel[i], anel[(i + 1) % len(anel)]
                        mid = Point((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2)
                        if guia.contains(mid): continue
                        d = np.array([p1[0] - p0[0], p1[1] - p0[1]]); Ld = np.linalg.norm(d)
                        if Ld < 1e-3: continue
                        nr = np.array([d[1], -d[0]]) / Ld; y0, y1 = alt(*p0), alt(*p1)
                        if min(y0, y1) <= Y_BASE + 0.01: continue
                        b0 = len(V)
                        for (x, z), y, u in (((p0[0], p0[1]), y0, 0), ((p1[0], p1[1]), y1, Ld), ((p1[0], p1[1]), Y_BASE, Ld), ((p0[0], p0[1]), Y_BASE, 0)):
                            V.append((x, y, z)); N.append((nr[0], 0, nr[1])); TG.append((d[0] / Ld, 0, d[1] / Ld, -1)); UV.append((0.5 * u, 0.5 * y))
                        a3, b3, c3 = np.array(V[b0]), np.array(V[b0 + 1]), np.array(V[b0 + 2]); nn = np.cross(b3 - a3, c3 - a3)
                        T1 += [(b0, b0 + 1, b0 + 2), (b0, b0 + 2, b0 + 3)] if nn[0] * nr[0] + nn[2] * nr[1] > 0 else [(b0, b0 + 2, b0 + 1), (b0, b0 + 3, b0 + 2)]
            V = np.array(V); V32 = V.astype(np.float32).astype(np.float64)
            T0 = [t for t in T0 if np.linalg.norm(np.cross(V32[t[1]] - V32[t[0]], V32[t[2]] - V32[t[0]])) > 2e-7]
            if T0: PECAS.append(V[np.array(T0)])
            subs = [[] for _ in dono["m"]["subs"]]; subs[sub_topo] = T0; subs[sub_par] = list(subs[sub_par]) + T1
            VL = (V - dono["off"]) / dono["sc"]
            # visual do dono (+ colisão própria, se for outra malha usada só por ele)
            alvos = [(dono["arq"], dono["fid"])]
            for fidc, guidc in componentes(dono["go"]).get("col", []):
                if (fidc, guidc) != (dono["fid"], dono["guid"]):
                    if usos(fidc, guidc) == 1 and achar_guid(guidc): alvos.append((achar_guid(guidc), fidc))
                    else: rel.setdefault("colisao_compartilhada_nao_mexida", []).append((lug["nome"], fidc, guidc))
            for arq, fid in alvos:
                base = novos.get(arq) or open(arq, encoding="utf-8").read(); partida.setdefault(arq, md5(arq))
                novos[arq] = trocar_doc(base, fid, lambda t: escrever(t, VL, np.array(N), np.array(TG), np.array(UV), subs))
            # membros: visual com 0 triângulo
            for it in itens[1:]:
                base = novos.get(it["arq"]) or open(it["arq"], encoding="utf-8").read(); partida.setdefault(it["arq"], md5(it["arq"]))
                novos[it["arq"]] = trocar_doc(base, it["fid"], lambda t: vazio(t))
            rel["lugares"][lug["nome"]] = dict(dono=dono["cam"], membros=[it["cam"] for it in itens[1:]], area_m2=round(F.area, 1),
                calcadas_absorvida_tri=len(absorv[li]), material=mat_topo, uv_por_m=round(uvm, 4), vertices=len(V), tri_topo=len(T0), tri_parede=len(T1),
                caixa=[round(v, 1) for v in F.bounds], y=[round(float(V[np.array(T0).ravel(), 1].min()), 3), round(float(V[np.array(T0).ravel(), 1].max()), 3)] if T0 else None)
        else:  # modo fresta: o dono fica, a fresta com a Calcadas vira triângulos novos do dono
            tira_dono = set()
            if PECAS:
                if "ALT_PECAS" not in globals(): globals()["ALT_PECAS"] = Alturas(PECAS); globals()["FPEC_P"] = prepared.prep(unary_union(Fpec).buffer(0.001))
                m = dono["m"]
                for k in range(len(m["subs"])):
                    for i, t in enumerate(tris_sub(m, k)):
                        p = dono["P"][t]
                        if FPEC_P.contains(tri2d(p)):
                            c = p.mean(0); yp = ALT_PECAS(c[0], c[2])
                            if p[:, 1].max() <= yp + 0.03: tira_dono.add((k, i))
            pg = lug["pegada"]
            viz = [cpols[j] for j in carv.query(pg.buffer(0.2))]
            if not viz: continue
            C = unary_union(viz)
            U = unary_union([pg, C]); fecho = U.buffer(FECHO, join_style="mitre").buffer(-FECHO, join_style="mitre")
            gap = fecho.difference(U); gap = unary_union([g for g in geoms(gap) if g.area > 1e-5 and g.distance(pg) < 0.01 and g.distance(C) < 0.01])
            for G in Fpec: gap = gap.difference(G)   # irmãos de LOD (L0/L1/L2) fecham a MESMA fresta
            ov = [outros[j] for j in outros_arv.query(gap)] if not gap.is_empty else []
            if ov: gap = gap.difference(unary_union(ov))
            gap = unary_union([g for g in geoms(gap) if g.geom_type == "Polygon" and g.area > 1e-5])
            if gap.is_empty and not tira_dono: rel["lugares"][lug["nome"]] = dict(dono=dono["cam"], fresta_m2=0); continue
            if not gap.is_empty: Fs.append(gap); POL[lug["nome"]] = gap.wkt
            alt = Alturas([dono["P"][dono["topo"]], cpos[[j for j in carv.query(pg.buffer(0.3))]]])
            m = dono["m"]; nv0 = m["nv"]
            f = np.frombuffer(m["raw"].tobytes(), np.float32).reshape(nv0, m["stride"] // 4)
            ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", m["txt"])]
            uvoff = ch[4][1] // 4
            V = list(dono["P"]); N = list(f[:, 3:6]); TG = list(f[:, 6:10]); UV = list(f[:, uvoff:uvoff + 2])
            uvm = uv_por_metro(m, dono["P"], dono["topo"])
            novos_t = []
            for r in geoms(gap):
                an = [np.array(orient(r, 1.0).exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in r.interiors]
                pts = np.vstack(an); fins = np.cumsum([len(x) for x in an]).astype(np.uint32)
                tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3); b0 = len(V)
                for x, z in pts: V.append(np.array((x, alt(x, z), z))); N.append(np.array((0, 1, 0))); TG.append(np.array((1, 0, 0, -1))); UV.append(np.array((uvm * x, uvm * z)))
                for t in tri:
                    a_, b_, c_ = pts[t[0]], pts[t[1]], pts[t[2]]
                    cr = (b_[0] - a_[0]) * (c_[1] - a_[1]) - (b_[1] - a_[1]) * (c_[0] - a_[0])
                    if abs(cr) < 1e-8: continue
                    novos_t.append((b0 + t[0], b0 + t[2], b0 + t[1]) if cr > 0 else (b0 + t[0], b0 + t[1], b0 + t[2]))
            V = np.array(V, dtype=np.float64); VL = (V - dono["off"]) / dono["sc"]
            subs = [[t for i, t in enumerate(tris_sub(m, k)) if (k, i) not in tira_dono] for k in range(len(m["subs"]))]
            ksub = max(range(len(subs)), key=lambda k: len(subs[k])); subs[ksub] = subs[ksub] + novos_t
            alvos = [(dono["arq"], dono["fid"])]
            for fidc, guidc in componentes(dono["go"]).get("col", []):
                if (fidc, guidc) != (dono["fid"], dono["guid"]) and usos(fidc, guidc) == 1: alvos.append((achar_guid(guidc), fidc))
            for arq, fid in alvos:
                if arq is None: continue
                base = novos.get(arq) or open(arq, encoding="utf-8").read(); partida.setdefault(arq, md5(arq))
                novos[arq] = trocar_doc(base, fid, lambda t: escrever(t, VL, np.array(N), np.array(TG), np.array(UV), subs))
            rel["lugares"][lug["nome"]] = dict(dono=dono["cam"], fresta_m2=round(gap.area, 3), tri_novos=len(novos_t), tri_tirados_sob_peca=len(tira_dono), caixa=[round(v, 1) for v in gap.bounds])
    print("peças prontas", flush=True)
    # ------------------------------------------------ 3) Calcadas: sai o absorvido + paredes de dentro
    tira = {}
    for j in tirar_c: k, i = ctop[j]; tira.setdefault(int(k), set()).add(int(i))
    tira.setdefault(4, set()).update(sai_paredes)
    subs_c = [np.array([t for i, t in enumerate(Tc[k]) if i not in tira.get(k, set())]).reshape(-1) - cal["subs"][k]["baseVertex"] if len(Tc[k]) else np.zeros(0, np.int64) for k in range(len(Tc))]
    novos[ARQ_CAL] = regravar_indices(cal, subs_c)
    rel["calcadas_sai"] = {str(k): len(v) for k, v in tira.items()}
    # ------------------------------------------------ 4) Preenchimento: sai o que fica inteiro debaixo de uma peça; o resto que
    #     ficar coplanar/acima de piso visível sai se o chão continua coberto sem ele (nada desce de altura)
    FU = unary_union(Fs); FUp = prepared.prep(FU.buffer(0.001))
    tira_p = {}
    for k, T in enumerate(Tp):
        for i, t in enumerate(T):
            p = Pp[t]
            if p[:, 1].max() <= 0.48 and FUp.contains(tri2d(p)): tira_p.setdefault(k, set()).add(i)
    print("preenchimento: tirados", sum(len(v) for v in tira_p.values()), flush=True)
    # piso visível depois: Calcadas que fica + peças + outros pisos
    vis = [cpos[j] for j in resto_c]
    for arq, txt in novos.items():
        pass
    global PECAS_G, OUTROS_T_G; PECAS_G = PECAS; OUTROS_T_G = OUTROS_ALL
    alt_vis = Alturas_piso(vis, Fs, novos, L_)
    usados = set()
    for k in range(len(Tp)):
        if not len(Tp[k]): continue
        cima = set(map(tuple, faces(Pp, Tp[k], 1).tolist()))
        for i, t in enumerate(Tp[k]):
            if i in tira_p.get(k, set()) or tuple(t.tolist()) not in cima: continue
            usados.update(int(v) for v in t)
    # vértices de remendo que atravessam a borda de uma peça (podem não ter piso exatamente embaixo)
    FUi = prepared.prep(FU)
    borda = set()
    for k in range(len(Tp)):
        for i, t in enumerate(Tp[k]):
            if i in tira_p.get(k, set()): continue
            if FUi.intersects(tri2d(Pp[t])): borda.update(int(v) for v in t)
    # remendo coplanar/saliente (até 12 cm) sobre piso visível: se o piso cobre o triângulo inteiro (3 vértices + centro),
    # o remendo SAI (o piso de baixo/do lado fica). O que fica com parte FORA de piso é tratado logo abaixo (sai se nada fica
    # sem chão; senão fica como está e é listado). Nenhum vértice muda de altura.
    def sob_piso(x, y, z):   # há piso ali que esconde o remendo (acima dele) ou que ele cobre por até 12 cm (saliente)
        yf = alt_vis(x, z); return yf is not None and y <= yf + 0.12, yf
    sai2 = {}; area_sai2 = 0.0
    for k in range(len(Tp)):
        if not len(Tp[k]): continue
        cima = set(map(tuple, faces(Pp, Tp[k], 1).tolist()))
        for i, t in enumerate(Tp[k]):
            if i in tira_p.get(k, set()) or tuple(t.tolist()) not in cima: continue
            p = Pp[t]; c = p.mean(0); ys = []
            ok = True
            for q in list(p) + [c]:
                b_, yf = sob_piso(q[0], q[1], q[2])
                if not b_: ok = False; break
                ys.append(yf)
            if ok:      # o piso cobre o triângulo inteiro (coplanar, saliente até 12 cm ou escondido por baixo): sai
                sai2.setdefault(k, set()).add(i); area_sai2 += np.linalg.norm(np.cross(p[1] - p[0], p[2] - p[0])) / 2
    for k, v in sai2.items(): tira_p.setdefault(k, set()).update(v)
    subs_p = [np.array([t for i, t in enumerate(Tp[k]) if i not in tira_p.get(k, set())]).reshape(-1) - pre["subs"][k]["baseVertex"] if len(Tp[k]) else np.zeros(0, np.int64) for k in range(len(Tp))]
    txt_p = regravar_indices(pre, subs_p)
    usados = set()
    for k in range(len(Tp)):
        if not len(Tp[k]): continue
        cima = set(map(tuple, faces(Pp, Tp[k], 1).tolist()))
        for i, t in enumerate(Tp[k]):
            if i in tira_p.get(k, set()) or tuple(t.tolist()) not in cima: continue
            usados.update(int(v) for v in t)
    # o que ficou (remendo com parte FORA de piso, tapando chão de verdade): desce por inteiro, mantendo a inclinação, só o
    # necessário para ficar 6 mm abaixo de todo piso que o cobre (amostras em 21 pontos do triângulo) — escondido, não tirado
    # remendo que ficou com parte FORA de piso mas que fica coplanar/saliente (até 12 cm) sobre um piso em algum ponto:
    # SAI também, se nenhum pedaço dele ficar sem chão — cada um dos 21 pontos de amostra tem de estar coberto por um piso
    # (peça, Calcadas, lote, praça, asfalto...) ou por outro remendo que fica. Nada é deslocado de altura.
    W = [(i / 5, j / 5) for i in range(6) for j in range(6 - i)]
    cand, resto_up = [], []
    for k in range(len(Tp)):
        if not len(Tp[k]): continue
        cima = set(map(tuple, faces(Pp, Tp[k], 1).tolist()))
        for i, t in enumerate(Tp[k]):
            if i in tira_p.get(k, set()) or tuple(t.tolist()) not in cima: continue
            p = Pp[t]; conflito = False
            for u, v in W:
                q = p[0] + u * (p[1] - p[0]) + v * (p[2] - p[0])
                if any(yf - 0.005 <= q[1] <= yf + 0.12 for yf in alt_vis.todas(q[0], q[2])): conflito = True; break
            (cand if conflito else resto_up).append((k, i))
    # índice dos remendos que ficam (para saber se cobrem o chão que o candidato deixaria)
    RT = np.array([Pp[Tp[k][i]] for k, i in resto_up]) if resto_up else np.zeros((0, 3, 3))
    ridx = {}
    if len(RT):
        mn = np.floor(RT[:, :, [0, 2]].min(1) / 2).astype(int); mx = np.floor(RT[:, :, [0, 2]].max(1) / 2).astype(int)
        for j in range(len(RT)):
            for gx in range(mn[j, 0], mx[j, 0] + 1):
                for gz in range(mn[j, 1], mx[j, 1] + 1): ridx.setdefault((gx, gz), []).append(j)
    def coberto_resto(x, z):
        for j in ridx.get((int(np.floor(x / 2)), int(np.floor(z / 2))), []):
            a, b, c = RT[j]; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
            if abs(d) < 1e-14: continue
            u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
            if u >= -1e-7 and v >= -1e-7 and u + v <= 1 + 1e-7: return True
        return False
    sai3 = {}; fica = []; area3 = 0.0; area_fica = 0.0
    for k, i in cand:
        p = Pp[Tp[k][i]]; ok = True
        for u, v in W:
            q = p[0] + u * (p[1] - p[0]) + v * (p[2] - p[0])
            if not alt_vis.todas(q[0], q[2]) and not coberto_resto(q[0], q[2]): ok = False; break
        A3 = np.linalg.norm(np.cross(p[1] - p[0], p[2] - p[0])) / 2
        if ok: sai3.setdefault(k, set()).add(i); area3 += A3
        else: fica.append((k, i, [round(float(x), 2) for x in p.mean(0)])); area_fica += A3
    for k, v in sai3.items(): tira_p.setdefault(k, set()).update(v)
    subs_p = [np.array([t for i, t in enumerate(Tp[k]) if i not in tira_p.get(k, set())]).reshape(-1) - pre["subs"][k]["baseVertex"] if len(Tp[k]) else np.zeros(0, np.int64) for k in range(len(Tp))]
    txt_p = regravar_indices(pre, subs_p)
    baixar = {}   # nenhum vértice é deslocado
    rel["preench_parcial_tirado"] = {"tri": sum(len(v) for v in sai3.values()), "m2": round(area3, 2)}
    rel["preench_parcial_fica"] = {"tri": len(fica), "m2": round(area_fica, 2), "motivo": "tapa chão que nenhum piso cobre (tirar abriria buraco)",
                                   "onde_20m": {}}
    for k, i, c in fica:
        key = "x%d z%d" % (int(c[0] // 20) * 20, int(c[2] // 20) * 20); rel["preench_parcial_fica"]["onde_20m"][key] = rel["preench_parcial_fica"]["onde_20m"].get(key, 0) + 1
    rel["preench_coberto_tirado"] = {"tri": sum(len(v) for v in sai2.values()), "m2": round(area_sai2, 2)}
    novos[ARQ_PRE] = txt_p
    rel["preench_sai"] = {str(k): len(v) for k, v in tira_p.items()}; rel["preench_vertices_baixados"] = len(baixar)
    rel["preench_baixados_por_20m"] = {}
    for v, yn in baixar.items():
        key = "x%d z%d" % (int(Pp[v][0] // 20) * 20, int(Pp[v][2] // 20) * 20); rel["preench_baixados_por_20m"][key] = rel["preench_baixados_por_20m"].get(key, 0) + 1
    # ------------------------------------------------ saída
    os.makedirs(os.path.join(AQUI, "novos"), exist_ok=True)
    mapa_saida = {}
    for arq, txt in novos.items():
        rel_p = os.path.relpath(arq, UNITY).replace("\\", "/"); dst = os.path.join(AQUI, "novos", rel_p.replace("/", "__"))
        open(dst, "w", encoding="utf-8", newline="\n").write(txt)
        mapa_saida[rel_p] = dict(novo=os.path.basename(dst), md5_partida=partida.get(arq) or md5(arq), md5_novo=md5(dst))
    rel["arquivos"] = mapa_saida; rel["lascas_incorporadas"] = {"n": LASCAS[0], "m2": round(LASCAS[1], 4)}; rel["remendo_borda_incorporado"] = {"tri": LASCAS[2], "m2": round(LASCAS[3], 3)}
    open(os.path.join(AQUI, "novos", "pegadas.wkt"), "w").write(unary_union(Fs).wkt)
    json.dump(POL, open(os.path.join(AQUI, "novos", "pegadas_por_lugar.json"), "w", encoding="utf-8"))
    json.dump(sorted(OUTROS_OBJ), open(os.path.join(AQUI, "novos", "outros_pisos.json"), "w", encoding="utf-8"), indent=0)
    json.dump(rel, open(os.path.join(AQUI, "novos", "relatorio.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print(json.dumps({k: v for k, v in rel.items() if k != "preench_baixados_por_20m"}, indent=1, ensure_ascii=False)[:6000])

def trocar_doc(txt, fid, f):
    partes = re.split(r"(\n--- !u!43 &-?\d+\n)", txt)
    if len(partes) == 1: return f(txt)
    for i in range(1, len(partes), 2):
        if partes[i].strip().endswith("&" + fid):
            partes[i + 1] = f("X" + partes[i + 1])[1:]; return "".join(partes)
    raise SystemExit("fileID %s não achado" % fid)

def vazio(txt):
    txt = re.sub(r"(    firstByte: )\d+(\n    indexCount: )\d+", r"\g<1>0\g<2>0", txt)
    return re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", "  m_IndexBuffer: ", txt, count=1, flags=re.M)

def mover_y(txt, m, baixar):
    f = np.frombuffer(m["raw"].tobytes(), np.float32).reshape(m["nv"], m["stride"] // 4).copy()
    for v, y in baixar.items(): f[v, 1] = y
    return re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + f.tobytes().hex(), txt, count=1, flags=re.M)

class Alturas_piso:
    """piso visível depois da troca (mapa inteiro): Calcadas que fica + peças novas + todo outro piso; face de cima mais alta.
    Índice em grade de 2 m (numpy), sem objetos shapely — memória baixa."""
    def __init__(self, vis, Fs, novos, L_):
        tris = list(vis)
        for P_ in PECAS_G: tris += list(P_)
        tris += list(OUTROS_T_G)
        self.T = np.array(tris, dtype=np.float64); self.idx = {}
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
    def _cobre(self, x, z):
        best = None
        for j in self.idx.get((int(np.floor(x / 2)), int(np.floor(z / 2))), []):
            a, b, c = self.T[j]; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
            if abs(d) < 1e-14: continue
            u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
            if u >= -1e-7 and v >= -1e-7 and u + v <= 1 + 1e-7:
                y = a[1] + u * v0[1] + v * v1[1]; best = y if best is None or y > best else best
        return best
    def __call__(self, x, z, perto=False):
        best = self._cobre(x, z)
        if best is not None or not perto: return best
        # vértice de remendo que atravessa a borda de peça: piso mais alto a até 0,5 m
        ys = []
        for dx in (-0.5, 0, 0.5):
            for dz in (-0.5, 0, 0.5):
                y = self._cobre(x + dx, z + dz)
                if y is not None: ys.append(y)
        return max(ys) if ys else None

if __name__ == "__main__":
    main()
