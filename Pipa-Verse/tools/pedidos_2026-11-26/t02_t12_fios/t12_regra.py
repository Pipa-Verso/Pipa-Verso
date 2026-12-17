# T12 (26/11/2026): regra de ligação dos postes, corrigida. Usada por t12_rede_nova.py (gerador) e por t12_plano.py (rede de hoje).
# Eduardo: "Os fios dos postes estão passando por dentro das ruas ... tu conectou postes que não precisava conectar."
# Regra antiga (tools/energia/cidade/rede_nova.py): esquinas (172-184), ilhas (226-257) e ramais (196-223) ligavam no poste MAIS PERTO,
# só recusando vão que passava por prédio — sem olhar asfalto, lado da rua nem nível (viaduto x rua de baixo).
# Regra nova (todos os passos):
#   R1 nunca por dentro da rua: vão com mais de ASF_TOL sobre o asfalto que não ATRAVESSA um eixo de rua (anda dentro dela, ex. do
#      canteiro central para a calçada) sai. Diagonal (< TRAV_ANG do eixo atravessado) sai.
#   R2 mesmo lado: ligar com o outro lado da PRÓPRIA rua só se for a única ligação daquela parte da rede (passo 'ilha'), em ângulo reto.
#      Atravessar OUTRA rua em ângulo reto só a linha que segue na mesma calçada passando a esquina (passo 'linha'). Esquina que
#      atravessa e ramal que atravessa: nunca.
#   R3 mesmo nível: |Δz| entre as bases ≤ NIVEL_MAX, ou rampa contínua (|Δz|/L ≤ RAMPA_MAX) — viaduto x rua de baixo é recusado.
#   R4 altura segura: o cabo mais baixo (telecom 2, Z_TEL2 acima da base, flecha 0,02·L — gerar_rede_blender.py:249/286) tem de ficar
#      ≥ ALT_MIN acima do terreno em todo o vão: z(t) = zA + (zB-zA)·t + Z_TEL2 − 4·f·L·t(1−t), f = 0,02.
import json, math, os, numpy as np
from shapely.geometry import Polygon, LineString, Point
from shapely.ops import unary_union
from shapely.prepared import prep
ASF_TOL, TRAV_ANG, TRAV_MAX = 0.30, 60.0, 30.0      # 30 m: avenida larga atravessada em ângulo reto
NIVEL_MAX, RAMPA_MAX = 1.5, 0.12
Z_TEL2, F_TEL, ALT_MIN = 5.9, 0.02, 4.5         # 4,5 m = piso da conferência do gerador (gerar_rede_blender.py:338); NBR 15688 calçada
J = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/malha/malha.json", encoding="utf-8"))
def _pol(chaves):
    ps = []
    for k in chaves:
        v, t = J[k]["v"], J[k]["t"]
        for tri in t:
            p = Polygon([(v[a][0], v[a][1]) for a in tri])
            if p.area > 1e-4: ps.append(p)
    return unary_union(ps).buffer(0.05).buffer(-0.05)
ASF = _pol([k for k in J if k.startswith("Asfalto")]); _ASF = prep(ASF)
EIXOS = [LineString([tuple(p) for p in e["pts"]]) for e in J["_eixos"] if len(e["pts"]) >= 2]
_G = np.load(os.path.join(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade", "altura_grade.npz"))
GX, GY, GZ = _G["x"], _G["y"], _G["z"]
def terreno(x, y):
    "altura do terreno (grade 2D da cidade, vizinho mais próximo)"
    i = np.abs(GY[:, 0] - y).argmin(); j = np.abs(GX[0, :] - x).argmin(); z = float(GZ[i, j])
    return z if z == z else -1e9                    # fora da grade (NaN): sem terreno
def asfalto_no_vao(a, b):
    s = LineString([a[:2], b[:2]]); return s.intersection(ASF).length if _ASF.intersects(s) else 0.0
def angulo_com_rua(a, b):
    "ângulo (graus) entre o vão e o eixo de rua mais próximo do meio do vão"
    m = Point((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); e = min(EIXOS, key=lambda L: L.distance(m))
    d = e.project(m); p0 = e.interpolate(max(0, d - 1)); p1 = e.interpolate(min(e.length, d + 1))
    tx, ty = p1.x - p0.x, p1.y - p0.y; vx, vy = b[0] - a[0], b[1] - a[1]
    c = abs(tx * vx + ty * vy) / ((math.hypot(tx, ty) or 1) * (math.hypot(vx, vy) or 1)); return math.degrees(math.acos(min(1, c)))
def nivel_ok(a, b):
    dz = abs(a[2] - b[2]); L = math.dist(a[:2], b[:2]) or 1e-6
    return dz <= NIVEL_MAX or dz / L <= RAMPA_MAX
def folga_minima(a, b, n=16):
    "menor altura (m) do cabo mais baixo sobre o terreno ao longo do vão"
    L = math.dist(a, b); m = 99.0
    for k in range(1, n):
        t = k / n; x = a[0] + (b[0] - a[0]) * t; y = a[1] + (b[1] - a[1]) * t
        z = a[2] + (b[2] - a[2]) * t + Z_TEL2 - 4 * F_TEL * L * t * (1 - t)
        chao = max(terreno(x, y), a[2] + (b[2] - a[2]) * t - 0.5)   # terreno, ou o piso entre as bases (rua/calçada)
        m = min(m, z - chao)
    return m
EIXO_ID = {id(L): i for i, L in enumerate(EIXOS)}
from shapely.strtree import STRtree
_TE = STRtree(EIXOS)
def eixos_cruzados(a, b):
    "[(índice do eixo, ângulo em graus)] de cada eixo de rua que o vão atravessa"
    s = LineString([a[:2], b[:2]]); out = []
    for i in _TE.query(s):
        e = EIXOS[int(i)]
        if not s.crosses(e) and not s.intersects(e): continue
        x = s.intersection(e)
        pts = [x] if x.geom_type == "Point" else [g for g in getattr(x, "geoms", []) if g.geom_type == "Point"]
        for q in pts:
            d = e.project(q); p0 = e.interpolate(max(0, d - 1)); p1 = e.interpolate(min(e.length, d + 1))
            tx, ty = p1.x - p0.x, p1.y - p0.y; vx, vy = b[0] - a[0], b[1] - a[1]
            c = abs(tx * vx + ty * vy) / ((math.hypot(tx, ty) or 1) * (math.hypot(vx, vy) or 1))
            out.append((int(i), math.degrees(math.acos(min(1, c)))))
    return out
def classe_travessia(a, b, eixo_proprio=None):
    """None = não pisa no asfalto; 'dentro' = anda por dentro da rua sem atravessá-la (ex.: canteiro -> calçada em diagonal);
    'diagonal' = atravessa uma rua a menos de TRAV_ANG; 'propria' = atravessa a própria rua (vai para o outro lado);
    'reta' = atravessa outra rua em ângulo reto (a linha segue na mesma calçada passando a esquina)"""
    la = asfalto_no_vao(a, b)
    if la <= ASF_TOL: return None, la
    ex = eixos_cruzados(a, b)
    if not ex: return "dentro", la
    if any(g < TRAV_ANG for _, g in ex) or la > TRAV_MAX: return "diagonal", la
    if eixo_proprio is not None and any(i == eixo_proprio for i, _ in ex): return "propria", la
    return "reta", la
def motivo_vao(a, b, passo, eixo_proprio=None):
    """None se o vão a-b (x, y, z das bases) pode existir; senão o motivo. passo: 'linha' (postes seguidos da mesma rua),
    'esquina' (ponta de linha com outra linha), 'ilha' (única ligação de uma parte da rede)"""
    cl, la = classe_travessia(a, b, eixo_proprio)
    if cl == "dentro": return f"passa por dentro da rua ({la:.1f} m sobre o asfalto sem atravessar)"
    if cl == "diagonal": return f"cruza a rua em diagonal ({la:.1f} m de asfalto)"
    if cl == "propria" and passo != "ilha": return f"liga com o outro lado da rua ({la:.1f} m de asfalto)"
    if cl == "reta" and passo not in ("linha", "ilha"): return f"esquina atravessando a rua ({la:.1f} m de asfalto)"
    if not nivel_ok(a, b): return f"nível diferente (Δz {abs(a[2] - b[2]):.1f} m em {math.dist(a[:2], b[:2]):.1f} m)"
    f = folga_minima(a, b)
    if f < ALT_MIN: return f"cabo baixo ({f:.2f} m do chão)"
    return None
def motivo_ramal(a, b, travessia_ok=False):
    """ramal do poste a até a parede b (x, y, z do chão da casa). Nunca por dentro da rua nem em diagonal; nunca em nível diferente.
    Atravessar a rua em ângulo reto (≥ TRAV_ANG) até a casa da frente só com travessia_ok (quando não há poste certo do lado dela)."""
    cl, la = classe_travessia(a, b)
    if cl == "dentro": return f"ramal por dentro da rua ({la:.1f} m sobre o asfalto)"
    if cl == "diagonal": return f"ramal cruza a rua em diagonal ({la:.1f} m de asfalto)"
    if cl in ("reta", "propria") and not travessia_ok: return f"ramal atravessa a rua ({la:.1f} m de asfalto)"
    if abs(a[2] - b[2]) > NIVEL_MAX: return f"ramal em nível diferente (Δz {abs(a[2] - b[2]):.1f} m)"
    return None
