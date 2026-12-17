# Z-fighting (faces coplanares sobrepostas, mesma direcao, expostas) do mapa — 03/10/2026. Roda via tools/bl.sh.
# APLICA=False: so relata. APLICA=True: corta da face de MENOR prioridade a regiao coberta pela de maior prioridade
# (retangulos alinhados aos eixos: diferenca de retangulos; faces totalmente cobertas: apagadas). Escadas nunca sao cortadas.
# Exposicao: ponto 3 cm na frente do centro da sobreposicao fora de qualquer cuboide (tools/cuboides_unity.json + blocos_json das casas).
import bpy, bmesh, json, os, math, time, collections
import numpy as np
from mathutils import Vector

APLICA = False
T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
vl = bpy.context.view_layer; vl.update()
excl = set()


def walk(l):
    if l.exclude: excl.add(l.collection.name)
    for c in l.children: walk(c)


walk(vl.layer_collection)
# cuboides
cub = json.load(open(os.path.join(T, "cuboides_unity.json"), encoding="utf-8")); nomes = {c["n"] for c in cub}
for o in bpy.data.objects:
    bj = o.get("blocos_json")
    if bj:
        for b in json.loads(bj):
            if b["n"] in nomes: cub = [c for c in cub if c["n"] != b["n"]]
            cub.append(b); nomes.add(b["n"])
# Blender (X,Y,Z) = Unity (x,z,y): cuboide em Blender: cx=x, cy=z, cz=y
BX = np.array([[c["x"], c["z"], c["y"], c["sx"], c["sz"], c["sy"], math.radians(c["yaw"])] for c in cub])


def dentro(p):
    dx = p[0] - BX[:, 0]; dy = p[1] - BX[:, 1]; a = BX[:, 6]
    lx = dx * np.cos(a) - dy * np.sin(a); ly = dx * np.sin(a) + dy * np.cos(a)
    return bool(((np.abs(lx) <= BX[:, 3] / 2) & (np.abs(ly) <= BX[:, 4] / 2) & (p[2] >= BX[:, 2] - BX[:, 5] / 2) & (p[2] <= BX[:, 2] + BX[:, 5] / 2)).any())


PRIO = {"Telhado": 6, "Pedras": 5, "Marcas": 5, "Liso": 5, "Metal": 5, "Madeira": 5, "Placa": 5, "Vidros": 5, "Detalhe": 5, "Pichacao": 5, "Concreto": 5, "Toldo": 5, "Tijolo": 4, "Laje": 3, "Paredes": 2}
NUNCA = ("Escada", "EscadaMao", "EscadaLaje", "alvenaria", "piso", "ferro", "VaoMureta", "Corrimao", "Degrau")


def tipo(o):
    n = o.name
    if n.startswith("Casa_") and n.count("_") >= 2: t = n.split("_", 2)[2].split("_")[0].split(".")[0]
    else: t = n.split("_")[0].split(".")[0]
    return t


def prio(o):
    t = tipo(o)
    if any(t.startswith(x) for x in NUNCA) or (o.get("caminho_unity") or "").startswith("Escadas"): return 9
    return PRIO.get(t, 0)


EXCL_ME = ("Mata", "PlantaGLB", "AbGLB", "CaixaGLB", "PosteGLB", "Morro"); EXCL_N = ("Fios_", "Ramal_", "Vaso_", "Toldo")
objs = []
for o in bpy.data.objects:
    if o.type != 'MESH' or len(o.data.polygons) == 0: continue
    cols = [c.name for c in o.users_collection]
    if any(c in excl for c in cols) or o.data.name.startswith(EXCL_ME) or o.name.startswith(EXCL_N) or o.parent is not None and o.parent.name == "Mata": continue
    objs.append(o)
# faces por plano
grupos = collections.defaultdict(list)   # (eixo, coord_cm, sinal) -> [(obj_idx, poly_idx, pts2d(np), bbox)]
for oi, o in enumerate(objs):
    me = o.data; M = np.array(o.matrix_world); nv = len(me.vertices)
    co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); W = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    npol = len(me.polygons); nrm = np.empty(npol * 3, np.float32); me.polygons.foreach_get("normal", nrm); nrm = nrm.reshape(-1, 3) @ M[:3, :3].T
    nn = np.linalg.norm(nrm, axis=1); nrm = nrm / np.maximum(nn, 1e-9)[:, None]
    eixo = np.argmax(np.abs(nrm), axis=1); al = np.abs(nrm[np.arange(npol), eixo]) > 0.999
    for pi in np.nonzero(al)[0]:
        p = me.polygons[pi]; e = int(eixo[pi]); pts = W[list(p.vertices)]; c = pts[:, e].mean()
        uv = [i for i in (0, 1, 2) if i != e]; p2 = pts[:, uv]
        grupos[(e, int(round(c * 100)), int(np.sign(nrm[pi, e])))].append((oi, int(pi), p2, (p2[:, 0].min(), p2[:, 1].min(), p2[:, 0].max(), p2[:, 1].max())))
print("objetos:", len(objs), "planos:", len(grupos), f"({time.time()-T0:.0f}s)")


def clip(poly, a, b):
    out = []; n = len(poly)
    def lado(p): return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
    for i in range(n):
        P = poly[i]; Q = poly[(i + 1) % n]; lp = lado(P); lq = lado(Q)
        if lp >= 0: out.append(P)
        if (lp >= 0) != (lq >= 0):
            t = lp / (lp - lq); out.append((P[0] + t * (Q[0] - P[0]), P[1] + t * (Q[1] - P[1])))
    return out


def area(poly): return abs(sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))) / 2


def ccw(poly):
    s = sum((poly[(i + 1) % len(poly)][0] - poly[i][0]) * (poly[(i + 1) % len(poly)][1] + poly[i][1]) for i in range(len(poly)))
    return list(poly) if s < 0 else list(poly)[::-1]


def inter(p1, p2):
    poly = ccw([tuple(x) for x in p1]); q = ccw([tuple(x) for x in p2])
    for i in range(len(q)):
        poly = clip(poly, q[i], q[(i + 1) % len(q)])
        if len(poly) < 3: return None
    return poly


def e_rect(p2):
    if len(p2) != 4: return False
    xs = sorted(set(np.round(p2[:, 0], 4))); ys = sorted(set(np.round(p2[:, 1], 4))); return len(xs) == 2 and len(ys) == 2


# pares expostos
cortes = collections.defaultdict(list)   # (oi, pi) -> lista de retangulos cortadores (u0,v0,u1,v1)
apagar = set(); rel = collections.Counter(); ex = {}; npar = 0; n_nao_rect = 0
for key, lst in grupos.items():
    if len(lst) < 2: continue
    ids = np.array([x[0] for x in lst])
    if len(set(ids.tolist())) < 2 and len(set((x[0], objs[x[0]].data.polygons[x[1]].material_index) for x in lst)) < 2: continue
    bb = np.array([x[3] for x in lst]); ordem = np.argsort(bb[:, 0]); e, c, s = key
    for ii in range(len(lst)):
        i = ordem[ii]; jj = ii + 1
        while jj < len(lst) and bb[ordem[jj], 0] < bb[i, 2] - 0.005:
            j = ordem[jj]; jj += 1
            if bb[j, 1] >= bb[i, 3] - 0.005 or bb[j, 3] <= bb[i, 1] + 0.005: continue
            oa, ob = objs[lst[i][0]], objs[lst[j][0]]
            if oa is ob and oa.data.polygons[lst[i][1]].material_index == ob.data.polygons[lst[j][1]].material_index: continue
            pa, pb = prio(oa), prio(ob)
            if pa == 9 and pb == 9: continue
            poly = inter(lst[i][2], lst[j][2])
            if poly is None: continue
            a = area(poly)
            if a < 0.004: continue
            # exposicao
            cu = sum(p[0] for p in poly) / len(poly); cv = sum(p[1] for p in poly) / len(poly); p3 = [0.0, 0.0, 0.0]; p3[e] = c / 100.0 + s * 0.03
            uv = [k for k in (0, 1, 2) if k != e]; p3[uv[0]] = cu; p3[uv[1]] = cv
            if dentro(p3): continue
            npar += 1
            # quem perde: menor prioridade; empate: menor area de face
            if pa != pb: perde, ganha = (i, j) if pa < pb else (j, i)
            else:
                ai, aj = area([tuple(x) for x in lst[i][2]]), area([tuple(x) for x in lst[j][2]]); perde, ganha = (i, j) if ai >= aj else (j, i)
            kt = tuple(sorted([tipo(oa), tipo(ob)])); rel[kt] += 1
            if kt not in ex: ex[kt] = (oa.name, ob.name, round(a, 3), [round(v, 2) for v in p3])
            fp = lst[perde]; fg = lst[ganha]
            if a >= 0.97 * area([tuple(x) for x in fp[2]]): apagar.add((fp[0], fp[1]))
            elif e_rect(fp[2]) and e_rect(fg[2]): cortes[(fp[0], fp[1])].append(fg[3])
            else: n_nao_rect += 1
print(f"pares expostos: {npar}; faces a apagar: {len(apagar)}; faces a recortar: {len(cortes)}; nao retangulares (ficam): {n_nao_rect} ({time.time()-T0:.0f}s)")
print("por tipo:", rel.most_common(30))
for k, v in ex.items(): print("  ex", k, v)
obj_af = collections.Counter(objs[k[0]].name for k in list(apagar) + list(cortes)); print("objetos afetados:", len(obj_af), obj_af.most_common(15))
if APLICA:
    def rect_menos(r, c):
        """r=(u0,v0,u1,v1) menos c -> lista de retangulos"""
        u0, v0, u1, v1 = r; a0, b0, a1, b1 = max(c[0], u0), max(c[1], v0), min(c[2], u1), min(c[3], v1)
        if a0 >= a1 - 1e-6 or b0 >= b1 - 1e-6: return [r]
        out = []
        if a0 > u0 + 1e-4: out.append((u0, v0, a0, v1))
        if a1 < u1 - 1e-4: out.append((a1, v0, u1, v1))
        if b0 > v0 + 1e-4: out.append((a0, v0, a1, b0))
        if b1 < v1 - 1e-4: out.append((a0, b1, a1, v1))
        return out
    por_obj = collections.defaultdict(dict)
    for (oi, pi) in apagar: por_obj[oi][pi] = None
    for (oi, pi), cs in cortes.items():
        if pi not in por_obj[oi]: por_obj[oi][pi] = cs
    n_novas = 0; n_apag = 0
    for oi, faces in por_obj.items():
        o = objs[oi]; me = o.data; Mi = np.array(o.matrix_world.inverted()); bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        novas = []; remover = []
        for pi, cs in faces.items():
            f = bm.faces[pi]; remover.append(f)
            if cs is None: n_apag += 1; continue
            # plano da face em mundo
            pts = np.array([list(o.matrix_world @ v.co) for v in f.verts]); n = np.array(list(o.matrix_world.to_3x3() @ f.normal)); e = int(np.argmax(np.abs(n))); c = pts[:, e].mean(); uv = [k for k in (0, 1, 2) if k != e]
            r0 = (pts[:, uv[0]].min(), pts[:, uv[1]].min(), pts[:, uv[0]].max(), pts[:, uv[1]].max()); pecas = [r0]
            for cc in cs:
                nx = []
                for r in pecas: nx += rect_menos(r, cc)
                pecas = nx
            for (u0, v0, u1, v1) in pecas:
                if (u1 - u0) < 0.003 or (v1 - v0) < 0.003: continue
                quad = []
                for (u, v) in ((u0, v0), (u1, v0), (u1, v1), (u0, v1)):
                    p = [0.0, 0.0, 0.0]; p[e] = c; p[uv[0]] = u; p[uv[1]] = v; quad.append(np.array(p))
                # orientacao conforme a normal original
                nq = np.cross(quad[1] - quad[0], quad[2] - quad[0])
                if np.dot(nq, n) < 0: quad = quad[::-1]
                novas.append((quad, f.material_index, f.smooth))
        for quad, mi, sm in novas:
            vs = [bm.verts.new(Vector((Mi[:3, :3] @ q + Mi[:3, 3]).tolist())) for q in quad]
            try: nf = bm.faces.new(vs); nf.material_index = mi; nf.smooth = sm; n_novas += 1
            except ValueError: pass
        bmesh.ops.delete(bm, geom=remover, context='FACES')
        bm.to_mesh(me); bm.free(); me.update()
    print(f"aplicado: faces apagadas {n_apag}, recortadas {len(cortes)}, novas {n_novas}, objetos {len(por_obj)} ({time.time()-T0:.0f}s)")
