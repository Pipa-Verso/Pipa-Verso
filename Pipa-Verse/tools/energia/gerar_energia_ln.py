# Energia da Laje Nova (05/10/2026): postes de concreto (modelo_poste.py) ao lado dos postes de luz + fiação.
# Regras (como a fiação v2 da Vila):
#  - um lado de cada rua (o que tem mais postes de luz); poste de energia 1,2 m ao lado de um poste de luz,
#    vãos de ~26-36 m (pula postes de luz para não ficar um a cada 16 m); transformador a cada 4 postes;
#  - cruzeta perpendicular à rua; o poste não pode encostar em prédio (nem a cruzeta);
#  - por vão: 3 condutores de média tensão nos isoladores (flecha 1,5 %), baixa tensão multiplexada (2,5 %),
#    2 cabos de telecom (3 % e 3,5 %); o cabo mais baixo fica >= 4,5 m do chão e nenhum vão atravessa prédio;
#  - ruas ligadas entre si pelos postes mais próximos (árvore geradora, vão <= 45 m livre);
#  - ramais de serviço da baixa tensão até a fachada de cada prédio a <= 16 m (um por prédio, do poste mais perto).
# Tudo em Laje_Nova/LN_Energia, dentro da Laje_Nova.blend (fila tools/laje_nova).
import bpy, bmesh, json, math, os, collections
from mathutils import Vector, Matrix

E = r"D:\Pipa Verse\Pipa-Verse\tools\energia"
RUAS = json.load(open(os.path.join(E, "ln_ruas.json")))
LUZ = [Vector(p) for p in json.load(open(os.path.join(E, "ln_postes_luz.json")))]
TOPO, Z_CRUZ, Z_BT, Z_TEL1, Z_TEL2 = 9.3, 9.0, 7.3, 6.2, 5.9   # iguais ao modelo_poste.py
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()

CHAO = ("Calcadas", "Chao_", "Patamar", "Praca_", "Patio_", "Laje_Principal", "Morro")   # 05/10: asfalto, rampa e escada NÃO servem de base de poste


def raiz_de(ob):
    while ob.parent: ob = ob.parent
    return ob


def tipo_hit(ob):
    n = ob.name; r = raiz_de(ob).name
    if r.startswith(("Predio", "Ponte", "Passarela", "Guarda_corpos")) or n.startswith(("Predio", "Ponte", "Passarela", "Guarda_corpos")): return "predio"
    if n.startswith(CHAO): return "chao"
    if n.startswith(("Asfalto", "Rampa_", "Escada", "Sinalizacao", "Bueiros")): return "via"   # conta para altura do fio, não para base de poste
    return None


def chao(x, y, de=300.0):
    """(z do chão, tipo) sob (x, y): atravessa árvores, postes de luz, lonas; para em chão ou prédio"""
    o = Vector((x, y, de))
    for _ in range(40):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: return None, None
        t = tipo_hit(ob)
        if t: return loc.z, t
        o = loc - Vector((0, 0, 0.01))
    return None, None


MOTIVO = collections.Counter()


def predio_no_caminho(a, dn, dist):
    """primeiro prédio/ponte no raio (atravessa o resto): (loc, normal, objeto) ou None"""
    o = a.copy(); resto = dist
    for _ in range(30):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, o, dn, distance=resto)
        if not ok: return None
        if tipo_hit(ob) == "predio": return loc, n, ob
        avan = (loc - o).length + 0.01; o = loc + dn * 0.01; resto -= avan
        if resto <= 0: return None
    return None


def bate(a, b):
    """segmento a→b atravessa prédio/ponte?"""
    d = b - a; L = d.length
    if L < 1e-4: return False
    h = predio_no_caminho(a, d / L, L)
    if h: MOTIVO[h[2].name] += 1
    return h is not None


def larg(z):
    t = max(0.0, z) / TOPO
    return 0.16 + (0.07 - 0.16) * t


# ---------------------------------------------------------------- 1) posições
def eixo(pts, q):
    j = min(range(len(pts)), key=lambda k: (Vector(pts[k][:2]) - q.xy).length)
    a = Vector(pts[max(j - 2, 0)][:2]); b = Vector(pts[min(j + 2, len(pts) - 1)][:2])
    s = sum((Vector(pts[k + 1][:2]) - Vector(pts[k][:2])).length for k in range(j))
    return (b - a).normalized(), s, j


def posicao(k, d, nn, nome, s):
    """poste de energia ao lado do poste de luz k (1,2 m ou 2 m antes/depois), livre de prédio; ou None"""
    for desl in (1.2, -1.2, 2.0, -2.0):
        p = LUZ[k].xy + d * desl
        z, t = chao(p.x, p.y)
        if z is None or t != "chao" or abs(z - LUZ[k].z) > 0.5: continue     # mesmo piso do poste de luz
        base = Vector((p.x, p.y, z))
        livre = all(chao(p.x + dx, p.y + dy)[1] == "chao" for dx, dy in ((0.35, 0), (-0.35, 0), (0, 0.35), (0, -0.35)))
        cz = base + Vector((0, 0, Z_CRUZ)); n3 = Vector((nn.x, nn.y, 0)); d3 = Vector((d.x, d.y, 0))
        if livre and not bate(base + Vector((0, 0, 0.5)), base + Vector((0, 0, TOPO)))            and not bate(cz, cz + n3 * 1.15) and not bate(cz, cz - n3 * 1.15)            and not bate(base + Vector((0, 0, Z_BT)), base + Vector((0, 0, Z_BT)) - d3 * 0.5):
            return {"p": base, "x": d3, "y": n3, "rua": nome, "s": s}
    return None


# ---------------------------------------------------------------- 2) pontos de fixação
def ponto(pp, qual, k=0):
    p, X, Y = pp["p"], pp["x"], pp["y"]
    if qual == "mt": z = Z_CRUZ + 0.055 + 0.2; return p + X * (larg(Z_CRUZ) + 0.05) + Y * (0.85 * k) + Vector((0, 0, z))
    if qual == "bt": return p - X * (larg(Z_BT) + 0.07) + Vector((0, 0, Z_BT + 0.1))
    if qual == "tel1": return p - X * (larg(Z_TEL1) + 0.07) + Vector((0, 0, Z_TEL1))
    if qual == "tel2": return p - X * (larg(Z_TEL2) + 0.07) + Vector((0, 0, Z_TEL2))


def catenaria(a, b, flecha, seg=16):
    return [a.lerp(b, k / seg) - Vector((0, 0, 4.0 * flecha * (k / seg) * (1 - k / seg))) for k in range(seg + 1)]


def vao_ok(a, b):
    L = (a["p"] - b["p"]).length
    for qual, fl in (("mt", 0.015), ("bt", 0.025), ("tel2", 0.03)):
        ks = (-1, 0, 1) if qual == "mt" else (0,)
        for k in ks:
            pts = catenaria(ponto(a, qual, k), ponto(b, qual, k), fl * L, 10)
            for u in range(len(pts) - 1):
                if bate(pts[u], pts[u + 1]): return False
            if qual == "tel2":
                for q in pts[1:-1]:
                    z, t = chao(q.x, q.y, q.z - 0.05)
                    # 4,5 m sobre rua/calçada; 1,5 m sobre marquise/varanda/ponte (sem encostar)
                    if z is not None and q.z - z < (4.5 if t in ("chao", "via") else 1.5):
                        MOTIVO["altura<4.5 (%s)" % t] += 1
                        if MOTIVO["altura<4.5 (%s)" % t] <= 4: print("  baixo:", a["rua"], b["rua"], "L", round(L, 1), "postes z", round(a["p"].z, 2), round(b["p"].z, 2), "fio z", round(q.z, 2), "chão", round(z, 2), "em", round(q.x, 1), round(q.y, 1))
                        return False
    return True


# ---------------------------------------------------------------- 3) rede
postes = []        # dicts: p (Vector chão), x (dir linha), y (perp), rua, s
arestas = set()
usados = set()
for nome, r in RUAS.items():
    pts, lg, calc = r["pts"], r["larg"], r["calc"]
    if calc <= 0: continue
    off = lg / 2 + 0.45                     # postes de luz junto ao meio-fio (05/10)
    lados = {-1: [], 1: []}
    for k, q in enumerate(LUZ):
        if k in usados: continue
        d, s, j = eixo(pts, q)
        c = Vector(pts[j][:2]); nn = Vector((-d.y, d.x))
        dist = (q.xy - c).dot(nn)
        if abs(abs(dist) - off) < 0.9 and abs((q.xy - c).dot(d)) < 3.0:
            lados[1 if dist > 0 else -1].append((s, k, d, nn * (1 if dist > 0 else -1)))
    for s_, k, d, nn in lados[-1] + lados[1]: usados.add(k)
    # 05/10: os DOIS lados da rua (antes só um; prédios do outro lado ficavam a 25-40 m do poste e sem ramal)
    for lado in (1, -1):
        cand = [c for c in (posicao(k, d, nn, nome, s_) for s_, k, d, nn in sorted(lados[lado])) if c]
        if not cand: continue
        # caminho: do primeiro, pula para o candidato mais longe (vão <= 38 m) cujo vão é livre; se nenhum, o mais perto livre
        postes.append(cand[0]); atual = 0; nrua = 1
        while atual < len(cand) - 1:
            prox = None
            for c in range(len(cand) - 1, atual, -1):
                L = (cand[c]["p"] - cand[atual]["p"]).length
                if L <= 38.0 and vao_ok(cand[atual], cand[c]): prox = c; break
            if prox is None:                              # vão impossível: recomeça um trecho novo no próximo
                prox = atual + 1; postes.append(cand[prox]); atual = prox; nrua += 1; continue
            postes.append(cand[prox]); arestas.add((len(postes) - 2, len(postes) - 1)); atual = prox; nrua += 1
        print(f"{nome}: lado {lado}, {len(cand)} posições possíveis, {nrua} postes de energia")
n = len(postes)
print("postes de energia:", n)
pai = list(range(n))
def ach(q):
    while pai[q] != q: pai[q] = pai[pai[q]]; q = pai[q]
    return q
for a, b in arestas: pai[ach(a)] = ach(b)
pares = sorted(((postes[a]["p"] - postes[b]["p"]).length, a, b) for a in range(n) for b in range(a + 1, n))
for L, a, b in pares:
    if L > 45: break
    if ach(a) != ach(b) and vao_ok(postes[a], postes[b]): arestas.add((a, b)); pai[ach(a)] = ach(b)
print("bloqueios:", MOTIVO.most_common(12))
print("vãos:", len(arestas), "redes separadas:", len({ach(i) for i in range(n)}))


# ---------------------------------------------------------------- 3b) postes de vila (pátios, vielas)
# 05/10: prédio sem visada para nenhum poste de rua (pátio interno, segunda fileira) ganha um poste no chão livre
# perto da fachada, ligado ao poste mais perto por vão livre — como a rede entra nos becos da favela.
def tem_visada(pr, lista):
    corpo = next((m for m in pr.children if m.name.endswith("_Corpo")), None)
    cs = [corpo.matrix_world @ Vector(c) for c in corpo.bound_box]
    x0, x1 = min(v.x for v in cs), max(v.x for v in cs); y0, y1 = min(v.y for v in cs), max(v.y for v in cs)
    z_at = pr.get("cota_base", min(v.z for v in cs)) + 3.2
    for pp in lista:
        a0 = ponto(pp, "bt")
        if z_at > a0.z + 2.0: continue
        for q in (Vector((min(max(a0.x, x0), x1), min(max(a0.y, y0), y1))), Vector(((x0 + x1) / 2, y0)), Vector(((x0 + x1) / 2, y1)), Vector((x0, (y0 + y1) / 2)), Vector((x1, (y0 + y1) / 2))):
            dh = Vector((q.x - a0.x, q.y - a0.y, 0))
            if dh.length < 0.5 or dh.length > 25: continue
            h = predio_no_caminho(Vector((a0.x, a0.y, z_at)), dh.normalized(), dh.length + 3.0)
            if h and raiz_de(h[2]) == pr: return True
    return False, (x0, y0, x1, y1, z_at - 3.2)
predios_all = [o for o in bpy.data.collections["Laje_Nova"].all_objects if o.name.startswith("Predio") and o.parent is None]
n_vila = 0
for pr in predios_all:
    r_ = tem_visada(pr, postes)
    if r_ is True: continue
    x0, y0, x1, y1, zb_ = r_[1]
    cands = []
    for gx in range(int(x0 - 22), int(x1 + 23), 2):
        for gy in range(int(y0 - 22), int(y1 + 23), 2):
            if x0 - 2.5 < gx < x1 + 2.5 and y0 - 2.5 < gy < y1 + 2.5: continue      # nem dentro nem colado no prédio
            z, t = chao(gx, gy)
            if z is None or t != "chao" or abs(z - zb_) > 0.4: continue
            if not all(chao(gx + dx, gy + dy)[1] == "chao" for dx, dy in ((0.6, 0), (-0.6, 0), (0, 0.6), (0, -0.6))): continue
            base = Vector((gx, gy, z))
            if bate(base + Vector((0, 0, 0.3)), base + Vector((0, 0, TOPO))): continue
            dist_pr = Vector((gx - min(max(gx, x0), x1), gy - min(max(gy, y0), y1))).length
            cands.append((dist_pr, base))
    cands.sort(key=lambda c_: c_[0]); feito = False
    for dist_pr, base in cands[:140]:
        viz = sorted(((pp["p"] - base).length, i) for i, pp in enumerate(postes))
        for L, i in viz:
            if L > 50: break                                              # vão de vila até 50 m
            dx = postes[i]["p"] - base; X = Vector((dx.x, dx.y, 0)).normalized(); Y = Vector((-X.y, X.x, 0))
            novo_p = {"p": base, "x": X, "y": Y, "rua": "vila", "s": 0.0}
            cz = base + Vector((0, 0, Z_CRUZ))
            if bate(cz, cz + Y * 1.15) or bate(cz, cz - Y * 1.15): continue
            if not vao_ok(novo_p, postes[i]): continue
            if tem_visada(pr, [novo_p]) is not True: continue
            postes.append(novo_p); arestas.add((i, len(postes) - 1)); n_vila += 1; feito = True; break
        if feito: break
    print("poste de vila para", pr.name[7:], "ok" if feito else "NÃO achou lugar")
n = len(postes); print("postes de vila:", n_vila, "total de postes:", n)

# ---------------------------------------------------------------- 4) objetos
# 05/10 (Eduardo: "falta poste de energia e toda a fiação"): roda dentro da própria Laje_Nova.blend, coleção LN_Energia
raiz = bpy.data.collections["Laje_Nova"]
col = bpy.data.collections.get("LN_Energia") or bpy.data.collections.new("LN_Energia")
if col.name not in raiz.children: raiz.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)


def material(nome, cor, rug):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; m.diffuse_color = (*cor, 1); return m
MAT_MT = material("Cabo_MT_aluminio", (0.32, 0.33, 0.34), 0.45)
MAT_BT = material("Cabo_BT_preto", (0.02, 0.02, 0.022), 0.6)
MAT_TEL = material("Cabo_telecom_preto", (0.03, 0.03, 0.03), 0.65)

me_s, me_t = bpy.data.meshes["PosteEnergia_simples"], bpy.data.meshes["PosteEnergia_trafo"]
for i, pp in enumerate(postes):
    ob = bpy.data.objects.new(f"PosteEnergia_LN_{i:03d}", me_t if i % 4 == 2 else me_s); col.objects.link(ob)
    ob.matrix_world = Matrix.Translation(pp["p"]) @ Matrix.Rotation(math.atan2(pp["x"].y, pp["x"].x), 4, 'Z')
    pp["ob"] = ob


def tubo(bm, pts, raio, mi, lados=6):
    aneis = []
    for k, p in enumerate(pts):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        u = d.cross(Vector((0, 0, 1)))
        if u.length < 1e-4: u = Vector((1, 0, 0))
        u.normalize(); v = d.cross(u).normalized()
        aneis.append([bm.verts.new(p + (u * math.cos(2 * math.pi * q / lados) + v * math.sin(2 * math.pi * q / lados)) * raio) for q in range(lados)])
    for k in range(len(aneis) - 1):
        for q in range(lados):
            f = bm.faces.new((aneis[k][q], aneis[k][(q + 1) % lados], aneis[k + 1][(q + 1) % lados], aneis[k + 1][q])); f.material_index = mi


def objeto(nome, bm):
    me = bpy.data.meshes.new(nome)
    for m in (MAT_MT, MAT_BT, MAT_TEL): me.materials.append(m)
    bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); return ob


for a, b in sorted(arestas):
    A, B = postes[a], postes[b]; L = (A["p"] - B["p"]).length; bm = bmesh.new()
    # se a linha chega pelo lado "errado" (cruzeta virada), os isoladores trocam de ordem para não cruzar
    sinal = 1 if A["y"].dot(B["y"]) >= 0 else -1
    for k in (-1, 0, 1): tubo(bm, catenaria(ponto(A, "mt", k), ponto(B, "mt", k * sinal), 0.015 * L), 0.007, 0)
    tubo(bm, catenaria(ponto(A, "bt"), ponto(B, "bt"), 0.025 * L), 0.018, 1)
    tubo(bm, catenaria(ponto(A, "tel1"), ponto(B, "tel1"), 0.025 * L), 0.011, 2)
    tubo(bm, catenaria(ponto(A, "tel2"), ponto(B, "tel2"), 0.03 * L), 0.009, 2)
    objeto(f"Fios_LN_{a:03d}_{b:03d}", bm)

# ---------------------------------------------------------------- 5) ramais até os prédios
# um ramal por prédio, do poste mais perto (<= 25 m) com caminho livre: sai da armação de BT e chega na fachada
# voltada para o poste, ~3,2 m acima da base do prédio (acima da porta), com isolador de roldana na parede.
# O cabo só pode encostar no próprio prédio no último 1,2 m (sacada/marquise junto da fachada); nunca em outro.
n_ram = 0; sem = []; fontes = []          # fontes: pontos de fachada já ligados (para levar o cabo ao vizinho)
# 01/12/2026 (bug 6, APROVADO pelo Eduardo: "só fica poste a poste"): sem ramal de prédio (Ramal_LN_*): sem prédios para ligar,
# os dois laços abaixo (do poste e do vizinho) não fazem nada. True = como antes.
RAMAIS_CASAS = globals().get("RAMAIS_CASAS", False)
predios = [o for o in bpy.data.collections["Laje_Nova"].all_objects if o.name.startswith("Predio") and o.parent is None] if RAMAIS_CASAS else []
def caminho_livre(pts, pr, fim):
    for u in range(len(pts) - 1):
        a, b = pts[u], pts[u + 1]; dd = b - a; L = dd.length
        if L < 1e-4: continue
        o = a.copy(); dn = dd / L; resto = L
        for _ in range(20):
            ok, loc, n, i_, ob, mw = sc.ray_cast(dg, o, dn, distance=resto)
            if not ok: break
            if tipo_hit(ob) == "predio":
                if raiz_de(ob) != pr or (loc - fim).length > 1.2: return False
            avan = (loc - o).length + 0.01; o = loc + dn * 0.01; resto -= avan
            if resto <= 0: break
    return True
for pr in predios:
    corpo = next((m for m in pr.children if m.name.endswith("_Corpo")), None)
    if corpo is None: continue
    cs = [corpo.matrix_world @ Vector(c) for c in corpo.bound_box]
    x0, x1 = min(v.x for v in cs), max(v.x for v in cs); y0, y1 = min(v.y for v in cs), max(v.y for v in cs)
    zb = pr.get("cota_base", min(v.z for v in cs)); z_at = zb + 3.2
    cands = []
    for pp in postes:
        a0 = ponto(pp, "bt")
        if z_at > a0.z + 2.0: continue
        alvos = [Vector((min(max(a0.x, x0), x1), min(max(a0.y, y0), y1)))]               # ponto da planta mais perto do poste
        alvos += [Vector(((x0 + x1) / 2, y0)), Vector(((x0 + x1) / 2, y1)), Vector((x0, (y0 + y1) / 2)), Vector((x1, (y0 + y1) / 2))]
        for q in alvos:
            dirh = Vector((q.x - a0.x, q.y - a0.y, 0))
            if dirh.length < 0.5 or dirh.length > 30: continue
            h = predio_no_caminho(Vector((a0.x, a0.y, z_at)), dirh.normalized(), dirh.length + 3.0)
            if not h or raiz_de(h[2]) != pr: continue
            loc, nrm, ob = h; nh = Vector((nrm.x, nrm.y, 0))
            if nh.length < 0.5: continue
            fim = loc + nh.normalized() * 0.1
            cands.append(((fim - a0).length, pp, fim, nh.normalized()))
    cands.sort(key=lambda c_: c_[0]); feito = False
    for d, pp, fim, nrm in cands:
        a0 = ponto(pp, "bt"); pts = catenaria(a0, fim, 0.03 * d, 12)
        if not caminho_livre(pts, pr, fim): continue
        bm = bmesh.new(); tubo(bm, pts, 0.008, 1)
        r = bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.03, radius2=0.03, depth=0.08)
        bmesh.ops.transform(bm, matrix=Matrix.Translation(fim - nrm * 0.1) @ nrm.to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=r["verts"])
        caixa_b = bmesh.ops.create_cube(bm, size=1.0)                         # mão-francesa do isolador na parede
        bmesh.ops.transform(bm, matrix=Matrix.Translation(fim - nrm * 0.06) @ nrm.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Diagonal((0.03, 0.03, 0.12, 1)), verts=caixa_b["verts"])
        objeto(f"Ramal_LN_{pr.name[7:]}", bm); n_ram += 1; feito = True; fontes.append((fim, pr)); break
    if not feito: sem.append(pr)
# prédios sem visada para poste: o cabo vem da fachada do vizinho já ligado (<= 15 m, caminho livre), como na favela
for volta in range(3):
    resto = []
    for pr in sem:
        corpo = next((m for m in pr.children if m.name.endswith("_Corpo")), None)
        cs = [corpo.matrix_world @ Vector(c) for c in corpo.bound_box]
        x0, x1 = min(v.x for v in cs), max(v.x for v in cs); y0, y1 = min(v.y for v in cs), max(v.y for v in cs)
        zb = pr.get("cota_base", min(v.z for v in cs)); z_at = zb + 3.2
        cands = []
        for f0, prf in fontes:
            if abs(f0.z - z_at) > 3.5: continue
            for q in (Vector((min(max(f0.x, x0), x1), min(max(f0.y, y0), y1))), Vector(((x0 + x1) / 2, y0)), Vector(((x0 + x1) / 2, y1)), Vector((x0, (y0 + y1) / 2)), Vector((x1, (y0 + y1) / 2))):
                dirh = Vector((q.x - f0.x, q.y - f0.y, 0))
                if dirh.length < 0.5 or dirh.length > 15: continue
                h = predio_no_caminho(Vector((f0.x, f0.y, z_at)) + dirh.normalized() * 0.3, dirh.normalized(), dirh.length + 3.0)
                if not h or raiz_de(h[2]) != pr: continue
                loc, nrm, ob = h; nh = Vector((nrm.x, nrm.y, 0))
                if nh.length < 0.5: continue
                cands.append(((loc - f0).length, f0, prf, loc + nh.normalized() * 0.1, nh.normalized()))
        cands.sort(key=lambda c_: c_[0]); feito = False
        for d, f0, prf, fim, nrm in cands:
            pts = catenaria(f0, fim, 0.03 * d, 10)
            if not caminho_livre(pts[2:], pr, fim): continue
            bm = bmesh.new(); tubo(bm, pts, 0.008, 1)
            r = bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.03, radius2=0.03, depth=0.08)
            bmesh.ops.transform(bm, matrix=Matrix.Translation(fim - nrm * 0.1) @ nrm.to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=r["verts"])
            objeto(f"Ramal_LN_{pr.name[7:]}_de_{prf.name[7:]}", bm); n_ram += 1; feito = True; fontes.append((fim, pr)); break
        if not feito: resto.append(pr)
    sem = resto
print("ramais:", n_ram, "de", len(predios), "prédios; sem ramal:", [p_.name[7:] for p_ in sem])
bpy.ops.wm.save_mainfile()
print("salvo")
