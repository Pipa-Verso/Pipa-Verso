# Z-fighting v2 (03/10/2026): faces coplanares sobrepostas, MESMA direcao e expostas -> recorta da face de menor prioridade
# a regiao coberta pela(s) de maior prioridade (poligonos convexos: F \ G decomposto em pedacos convexos). Faces totalmente
# cobertas sao apagadas. Escadas nunca sao cortadas. Exposicao: 3 cm na frente do centro da sobreposicao fora de cuboide.
# APLICA=False so relata. Roda via tools/bl.sh no arquivo aberto (02_correcoes_0310.blend) e salva no mesmo arquivo.
import bpy, bmesh, json, os, math, time, collections
import numpy as np
from mathutils import Vector

APLICA = True
T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
vl = bpy.context.view_layer; vl.update(); excl = set()


def walk(l):
    if l.exclude: excl.add(l.collection.name)
    for c in l.children: walk(c)


walk(vl.layer_collection)
cub = json.load(open(os.path.join(T, "cuboides_unity.json"), encoding="utf-8")); nomes = {c["n"]: i for i, c in enumerate(cub)}
for o in bpy.data.objects:
    bj = o.get("blocos_json")
    if bj:
        for b in json.loads(bj):
            if b["n"] in nomes: cub[nomes[b["n"]]] = b
            else: nomes[b["n"]] = len(cub); cub.append(b)
BX = np.array([[c["x"], c["z"], c["y"], c["sx"], c["sz"], c["sy"], math.radians(c.get("yaw", 0))] for c in cub])


def dentro(p):
    dx = p[0] - BX[:, 0]; dy = p[1] - BX[:, 1]; a = BX[:, 6]
    lx = dx * np.cos(a) - dy * np.sin(a); ly = dx * np.sin(a) + dy * np.cos(a)
    return bool(((np.abs(lx) <= BX[:, 3] / 2) & (np.abs(ly) <= BX[:, 4] / 2) & (p[2] >= BX[:, 2] - BX[:, 5] / 2) & (p[2] <= BX[:, 2] + BX[:, 5] / 2)).any())


PRIO = {"Telhado": 6, "Pedras": 5, "Marcas": 5, "Liso": 5, "Metal": 5, "Madeira": 5, "Placa": 5, "Vidros": 5, "Detalhe": 5, "Pichacao": 5, "Concreto": 5, "Tijolo": 4, "Laje": 3, "Paredes": 2}
NUNCA = ("Escada", "EscadaMao", "EscadaLaje", "alvenaria", "piso", "ferro", "VaoMureta", "Corrimao")


def tipo(o):
    n = o.name
    t = n.split("_", 2)[2].split("_")[0].split(".")[0] if (n.startswith("Casa_") and n.count("_") >= 2) else n.split("_")[0].split(".")[0]
    return t


def prio(o):
    t = tipo(o)
    if any(t.startswith(x) for x in NUNCA) or (o.get("caminho_unity") or "").startswith("Escadas"): return 9
    return PRIO.get(t, 0)


EXCL_ME = ("Mata", "PlantaGLB", "AbGLB", "CaixaGLB", "PosteGLB", "Morro"); EXCL_N = ("Fios_", "Ramal_", "Vaso_", "Toldo", "Modelo_")
objs = []
for o in bpy.data.objects:
    if o.type != 'MESH' or len(o.data.polygons) == 0: continue
    if any(c.name in excl for c in o.users_collection) or o.data.name.startswith(EXCL_ME) or o.name.startswith(EXCL_N) or (o.parent is not None and o.parent.name == "Mata"): continue
    objs.append(o)
grupos = collections.defaultdict(list)
for oi, o in enumerate(objs):
    me = o.data; M = np.array(o.matrix_world); nv = len(me.vertices)
    co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); W = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    npol = len(me.polygons); nrm = np.empty(npol * 3, np.float32); me.polygons.foreach_get("normal", nrm); nrm = nrm.reshape(-1, 3) @ M[:3, :3].T
    nrm = nrm / np.maximum(np.linalg.norm(nrm, axis=1), 1e-9)[:, None]
    eixo = np.argmax(np.abs(nrm), axis=1); al = np.abs(nrm[np.arange(npol), eixo]) > 0.999
    for pi in np.nonzero(al)[0]:
        p = me.polygons[pi]; e = int(eixo[pi]); pts = W[list(p.vertices)]; c = pts[:, e].mean()
        uv = [i for i in (0, 1, 2) if i != e]; p2 = pts[:, uv]
        grupos[(e, int(round(c * 100)), int(np.sign(nrm[pi, e])))].append((oi, int(pi), p2, (p2[:, 0].min(), p2[:, 1].min(), p2[:, 0].max(), p2[:, 1].max())))
print("objetos:", len(objs), "planos:", len(grupos), f"({time.time()-T0:.0f}s)")


def lado(a, b, p): return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])


def clip(poly, a, b, manter_esq=True):
    out = []; n = len(poly)
    for i in range(n):
        P = poly[i]; Q = poly[(i + 1) % n]; lp = lado(a, b, P); lq = lado(a, b, Q)
        dentroP = lp >= -1e-9 if manter_esq else lp <= 1e-9; dentroQ = lq >= -1e-9 if manter_esq else lq <= 1e-9
        if dentroP: out.append(P)
        if dentroP != dentroQ:
            t = lp / (lp - lq); out.append((P[0] + t * (Q[0] - P[0]), P[1] + t * (Q[1] - P[1])))
    return out


def area(poly): return abs(sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))) / 2 if len(poly) >= 3 else 0.0


def ccw(poly):
    s = sum((poly[(i + 1) % len(poly)][0] - poly[i][0]) * (poly[(i + 1) % len(poly)][1] + poly[i][1]) for i in range(len(poly)))
    return list(poly) if s < 0 else list(poly)[::-1]


def inter(p1, p2):
    poly = ccw([tuple(x) for x in p1]); q = ccw([tuple(x) for x in p2])
    for i in range(len(q)):
        poly = clip(poly, q[i], q[(i + 1) % len(q)])
        if len(poly) < 3: return None
    return poly


def menos(poly, q):
    """poligono convexo poly menos convexo q -> lista de convexos"""
    q = ccw(q); pecas = []; resto = ccw(poly)
    for i in range(len(q)):
        a, b = q[i], q[(i + 1) % len(q)]
        fora = clip(resto, a, b, manter_esq=False)       # parte a direita da aresta (fora de q)
        if area(fora) > 1e-6: pecas.append(fora)
        resto = clip(resto, a, b, manter_esq=True)
        if len(resto) < 3: break
    return pecas


cortes = collections.defaultdict(list); apagar = set(); rel = collections.Counter(); npar = 0; subt = 0
for key, lst in grupos.items():
    if len(lst) < 2: continue
    e, c, s = key
    if e == 2 and s < 0 and c <= 2: continue        # faces viradas para baixo no nivel 0: embaixo do mapa
    ids = np.array([x[0] for x in lst]); bb = np.array([x[3] for x in lst]); ordem = np.argsort(bb[:, 0])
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
            cu = sum(p[0] for p in poly) / len(poly); cv = sum(p[1] for p in poly) / len(poly); p3 = [0.0, 0.0, 0.0]; p3[e] = c / 100.0 + s * 0.03
            uv = [k for k in (0, 1, 2) if k != e]; p3[uv[0]] = cu; p3[uv[1]] = cv
            if dentro(p3): continue
            npar += 1
            if pa != pb: perde, ganha = (i, j) if pa < pb else (j, i)
            else:
                ai, aj = area([tuple(x) for x in lst[i][2]]), area([tuple(x) for x in lst[j][2]]); perde, ganha = (i, j) if ai >= aj else (j, i)
            rel[tuple(sorted([tipo(oa), tipo(ob)]))] += 1
            # Guias_meio_fio (sobras do inst24_0 do Unity) coplanar com calcada/grama/bloco: a sobra e lixo -> some inteira
            if oa.name == "Guias_meio_fio" or ob.name == "Guias_meio_fio":
                g = i if oa.name == "Guias_meio_fio" else j; apagar.add((lst[g][0], lst[g][1])); continue
            fp = lst[perde]; fg = lst[ganha]
            if a >= 0.97 * area([tuple(x) for x in fp[2]]): apagar.add((fp[0], fp[1]))
            else: cortes[(fp[0], fp[1])].append([tuple(x) for x in fg[2]])
print(f"pares expostos: {npar}; faces a apagar: {len(apagar)}; faces a recortar: {len(cortes)} ({time.time()-T0:.0f}s)")
print("por tipo:", rel.most_common(30))
obj_af = collections.Counter(objs[k[0]].name for k in list(apagar) + list(cortes)); print("objetos afetados:", len(obj_af), obj_af.most_common(12))
if APLICA:
    por_obj = collections.defaultdict(dict)
    for (oi, pi) in apagar: por_obj[oi][pi] = None
    for (oi, pi), cs in cortes.items():
        if pi not in por_obj[oi]: por_obj[oi][pi] = cs
    n_novas = 0; n_apag = 0; n_rec = 0
    for oi, faces in por_obj.items():
        o = objs[oi]; me = o.data; Mi = np.array(o.matrix_world.inverted()); M = np.array(o.matrix_world)
        bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); novas = []; remover = []
        for pi, cs in faces.items():
            f = bm.faces[pi]; remover.append(f)
            if cs is None: n_apag += 1; continue
            pts = np.array([list(M[:3, :3] @ np.array(v.co) + M[:3, 3]) for v in f.verts]); n = M[:3, :3] @ np.array(f.normal); e = int(np.argmax(np.abs(n))); c = pts[:, e].mean(); uv = [k for k in (0, 1, 2) if k != e]
            pecas = [[tuple(x) for x in pts[:, uv]]]
            for q in cs:
                nx = []
                for pc in pecas: nx += menos(pc, q)
                pecas = nx
                if len(pecas) > 400: break
            n_rec += 1
            for pc in pecas:
                if area(pc) < 1e-5: continue
                quad = []
                for (u, v) in pc:
                    p = [0.0, 0.0, 0.0]; p[e] = c; p[uv[0]] = u; p[uv[1]] = v; quad.append(np.array(p))
                nq = np.cross(quad[1] - quad[0], quad[2] - quad[0])
                if np.dot(nq, n) < 0: quad = quad[::-1]
                novas.append((quad, f.material_index, f.smooth))
        for quad, mi, sm in novas:
            vs = [bm.verts.new(Vector((Mi[:3, :3] @ q + Mi[:3, 3]).tolist())) for q in quad]
            try:
                nf = bm.faces.new(vs); nf.material_index = mi; nf.smooth = sm; n_novas += 1
            except ValueError: pass
        bmesh.ops.delete(bm, geom=remover, context='FACES')
        bm.to_mesh(me); bm.free(); me.update()
    print(f"aplicado: faces apagadas {n_apag}, recortadas {n_rec}, novas {n_novas}, objetos {len(por_obj)} ({time.time()-T0:.0f}s)")
    bpy.ops.wm.save_mainfile(); print("salvo", bpy.data.filepath)
