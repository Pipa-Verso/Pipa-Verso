# Toldos v2 (02/10/2026): refaz os toldos das lojas da avenida a partir dos Toldo_*_lona existentes (ou de
# tools/toldos_lojas.json). Melhorias: braços 6 cm abaixo da lona (sem z-fighting), sanefa com ondas suaves (4 segmentos
# por onda), e lojas com marquise de concreto recebem o toldo ABAIXO da marquise, sobre a vitrine. Roda via tools/bl.sh.
import bpy, bmesh, json, math, os, random, collections, time
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time(); random.seed(31)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools"); PASTA = os.path.join(T, "fila_blender")
JSON = os.path.join(T, "toldos_lojas.json")
CORES = {"azul": (0.05, 0.12, 0.45), "vermelho": (0.55, 0.05, 0.05), "laranja": (0.75, 0.28, 0.05), "verde": (0.05, 0.30, 0.12), "amarelo": (0.80, 0.60, 0.05), "bordo": (0.35, 0.04, 0.10), "cinza": (0.22, 0.22, 0.24)}
dg = bpy.context.evaluated_depsgraph_get()

# ---------------------------------------------------------------- parâmetros das lojas
lojas = []
if os.path.exists(JSON):
    lojas = json.load(open(JSON, encoding="utf-8"))
else:
    for o in bpy.data.objects:
        if not (o.name.startswith("Toldo_") and "_lona" in o.name and o.type == 'MESH'): continue
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
        x0, x1 = min(p.x for p in pts), max(p.x for p in pts); y0 = min(p.y for p in pts); z1 = max(p.z for p in pts)
        cor = o.data.materials[0].name.replace("Lona_", "") if o.data.materials else "azul"
        lojas.append({"casa": o.parent.name if o.parent else None, "cx": (x0 + x1) / 2, "parede": y0 - 0.03, "largura": x1 - x0, "z": z1 - 0.15, "cor": cor})
    json.dump(lojas, open(JSON, "w", encoding="utf-8"), indent=1)
# funde entradas da mesma casa que se sobrepõem em X (|dz| < 0,4): um toldo só, da borda esquerda à direita
fund = []
for L in sorted(lojas, key=lambda L: (L["casa"], L["cx"])):
    x0, x1 = L["cx"] - L["largura"] / 2, L["cx"] + L["largura"] / 2
    for F in fund:
        if F["casa"] == L["casa"] and abs(F["z"] - L["z"]) < 0.4 and x0 < F["x1"] + 0.3 and x1 > F["x0"] - 0.3:
            F["x0"] = min(F["x0"], x0); F["x1"] = max(F["x1"], x1); break
    else: fund.append({**L, "x0": x0, "x1": x1})
for F in fund: F["cx"] = (F["x0"] + F["x1"]) / 2; F["largura"] = F["x1"] - F["x0"]
lojas = fund
print("lojas (depois de fundir duplicatas):", len(lojas))
for o in [o for o in bpy.data.objects if o.name.startswith("Toldo_")]: bpy.data.objects.remove(o)
for me in list(bpy.data.meshes):
    if me.users == 0 and me.name.startswith("Toldo_"): bpy.data.meshes.remove(me)


def material(nome, cor, rug=0.75, metal=0.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*cor, 1); return m
MAT_AL = material("Aluminio_toldo", (0.75, 0.76, 0.78), 0.35, 0.9)
# 01/12/2026 (Eduardo, APROVADO: toldo com ESPESSURA e ACABAMENTO): a lona era uma grade de face única + sanefa de uma camada
# (vista de baixo: plano chapado, sem borda). Agora: lona e sanefa com ESP de espessura (avesso + faixa em toda aresta aberta),
# abas laterais triangulares (da quina na parede até a barra da sanefa) e bainha na barra da sanefa. O mesmo conserto roda em
# runtime nos toldos já exportados (PipaVerse-Web Assets/PipaVerse/Scripts/Mundo/CorrecaoToldos.cs).
ESP = 0.02; BAINHA = 0.03; FOLGA_BAINHA = 0.006
def engrossar(bm, faces, esp=ESP):
    """Solidify à mão num subconjunto de faces: avesso (cópia esp para dentro da normal, face virada, liso como a lona) e uma
    faixa reta em cada aresta aberta do subconjunto (vértices próprios: a sombra da lona não escurece na quina)."""
    fs = set(faces)
    for f in faces: f.normal_update()
    vs = {v for f in faces for v in f.verts}; nrm = {}
    for v in vs:
        n = Vector((0, 0, 0))
        for f in v.link_faces:
            if f in fs: n += f.normal * f.calc_area()
        nrm[v] = n.normalized() if n.length > 1e-9 else Vector((0, 0, 1))
    bordas = {e for f in faces for e in f.edges if sum(1 for g in e.link_faces if g in fs) == 1}
    off = {v: bm.verts.new(v.co - nrm[v] * esp) for v in vs}
    for f in faces:
        g = bm.faces.new([off[v] for v in reversed(f.verts)]); g.smooth = f.smooth
    for e in bordas:
        f = next(g for g in e.link_faces if g in fs); vl = list(f.verts); i = vl.index(e.verts[0])
        a, b = (e.verts[0], e.verts[1]) if vl[(i + 1) % len(vl)] == e.verts[1] else (e.verts[1], e.verts[0])
        r = bm.faces.new((bm.verts.new(b.co), bm.verts.new(a.co), bm.verts.new(off[a].co), bm.verts.new(off[b].co))); r.smooth = False
def quad_fora(bm, pts, fora):
    """Face com vértices próprios virada para o lado de 'fora' (vira se a normal sair ao contrário)."""
    f = bm.faces.new([bm.verts.new(p) for p in pts]); f.normal_update()
    if f.normal.dot(fora) < 0: f.normal_flip()
    f.smooth = False; return f
def caixa(bm, c, ex, ey, ez):
    vs = [bm.verts.new(c + ex * sx + ey * sy + ez * sz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    for q in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): bm.faces.new([vs[i] for i in q])
def tubo(bm, a, b, raio, lados=10):
    dd = (b - a).normalized(); u = dd.cross(Vector((0, 0, 1)))
    if u.length < 1e-4: u = Vector((1, 0, 0))
    u.normalize(); v = dd.cross(u).normalized()
    an = [[bm.verts.new(p + (u * math.cos(2 * math.pi * q / lados) + v * math.sin(2 * math.pi * q / lados)) * raio) for q in range(lados)] for p in (a, b)]
    for q in range(lados): bm.faces.new((an[0][q], an[0][(q + 1) % lados], an[1][(q + 1) % lados], an[1][q]))
    bm.faces.new(an[0][::-1]); bm.faces.new(an[1])

n = 0; marq = 0
for L in lojas:
    col = bpy.data.collections.get(L["casa"]); e = next((o for o in col.objects if o.type == 'EMPTY'), None) if col else None
    if col is None or e is None: continue
    d = Vector((0, 1, 0)); t = Vector((1, 0, 0)); W = max(1.6, min(L["largura"], 7.0))
    # marquise? raio para baixo a 0,8 m da parede: laje horizontal da casa entre z-1,4 e z+0,8 -> toldo montado na PONTA da marquise
    partes = [o for o in col.objects if o.type == 'MESH' and not o.name.startswith("Toldo_") and not o.data.name.startswith(("PlantaGLB", "CaixaGLB"))]
    arv = [BVHTree.FromObject(o, dg) for o in partes if len(o.data.polygons)]
    zw = L["z"] + 0.15; PROF = 1.7; QUEDA = 0.55; na_marquise = False
    px = Vector((L["cx"], L["parede"] + 0.8, zw + 1.2)); topo_m = None; ob_m = None
    for o_, a_ in zip([o for o in partes if len(o.data.polygons)], arv):
        h = a_.ray_cast(px, Vector((0, 0, -1)), 3.0)
        if h[0] is not None and zw - 1.4 <= h[0].z <= zw + 0.8 and abs(h[1].z) > 0.7 and (topo_m is None or h[0].z > topo_m): topo_m = h[0].z; ob_m = o_
    yf = None
    if ob_m is not None:   # frente da marquise = maior Y dos vértices da laje nessa altura, na largura do toldo
        co_ = np.empty(len(ob_m.data.vertices) * 3, np.float32); ob_m.data.vertices.foreach_get("co", co_); co_ = co_.reshape(-1, 3)
        M_ = np.array(ob_m.matrix_world); co_ = co_ @ M_[:3, :3].T + M_[:3, 3]
        sel_ = np.abs(co_[:, 2] - topo_m) < 0.15
        if sel_.any(): yf = float(co_[sel_, 1].max())
    if topo_m is not None and yf is not None and yf > L["parede"] + 0.4:
        marq += 1; continue        # loja com marquise de concreto (a 2,4 m): a marquise já faz sombra; toldo ali ficaria baixo demais
    base = Vector((L["cx"], L["parede"], zw)) + d * 0.03
    base = Vector((L["cx"], L["parede"], zw)) + d * 0.03
    cor = L["cor"] if L["cor"] in CORES else "azul"; mat_l = material("Lona_" + cor, CORES[cor], 0.8)
    bm = bmesh.new(); NW, ND = 12, 6; grade = []
    for i in range(NW + 1):
        u = i / NW; lin = []
        for j in range(ND + 1):
            v = j / ND
            p = base + t * ((u - 0.5) * W) + d * (v * PROF) + Vector((0, 0, -v * QUEDA))
            sag = 0.05 * math.sin(math.pi * u) * math.sin(math.pi * v) + 0.02 * math.sin(math.pi * v)
            lin.append(bm.verts.new(p - Vector((0, 0, sag))))
        grade.append(lin)
    lona_f = [bm.faces.new((grade[i][j], grade[i + 1][j], grade[i + 1][j + 1], grade[i][j + 1])) for i in range(NW) for j in range(ND)]
    for f in lona_f: f.smooth = True
    # sanefa: ondas de 0,32 m, 4 segmentos por onda, perfil cosseno
    NS = max(8, int(round(W / 0.08))); frente = base + d * PROF + Vector((0, 0, -QUEDA)); topo_s = []; base_s = []
    for i in range(NS + 1):
        u = i / NS; p = frente + t * ((u - 0.5) * W) - Vector((0, 0, 0.02 * math.sin(math.pi * u)))
        topo_s.append(bm.verts.new(p)); onda = 0.07 * (0.5 - 0.5 * math.cos(2 * math.pi * i / 4))
        base_s.append(bm.verts.new(p - Vector((0, 0, 0.26 - onda))))
    san_f = [bm.faces.new((topo_s[i], topo_s[i + 1], base_s[i + 1], base_s[i])) for i in range(NS)]
    for f in san_f: f.smooth = True
    # 01/12/2026: abas laterais — leque da quina de baixo da sanefa sobre a borda lateral da lona (vértices próprios, 1 mm
    # para fora da borda da lona), virado para fora; depois cada parte ganha espessura e a barra da sanefa ganha a bainha
    abas = []
    for col, s_, qb in ((grade[0], -1, base_s[0]), (grade[NW], 1, base_s[NS])):
        fora = t * s_; D = qb.co + fora * 0.001; cad = [v.co + fora * 0.001 for v in col]
        vD = bm.verts.new(D); vc = [bm.verts.new(p) for p in cad]
        aba = []
        for j in range(ND):
            f = bm.faces.new((vD, vc[j], vc[j + 1])); f.normal_update()
            if f.normal.dot(fora) < 0: f.normal_flip()
            f.smooth = False; aba.append(f)
        abas.append(aba)
    engrossar(bm, lona_f); engrossar(bm, san_f)
    for aba in abas: engrossar(bm, aba)
    for i in range(NS):   # bainha: caixinha em volta da barra (6 mm mais grossa que a sanefa de cada lado, 3 cm de altura)
        a, b = base_s[i].co.copy(), base_s[i + 1].co.copy(); fr = d * FOLGA_BAINHA; ve = -d * (ESP + FOLGA_BAINHA)
        bx = Vector((0, 0, -0.004)); cm = Vector((0, 0, BAINHA))
        quad_fora(bm, (a + fr + bx, b + fr + bx, b + fr + cm, a + fr + cm), d)
        quad_fora(bm, (a + ve + bx, b + ve + bx, b + ve + cm, a + ve + cm), -d)
        quad_fora(bm, (a + fr + bx, b + fr + bx, b + ve + bx, a + ve + bx), Vector((0, 0, -1)))
        quad_fora(bm, (a + fr + cm, b + fr + cm, b + ve + cm, a + ve + cm), Vector((0, 0, 1)))
        if i == 0: quad_fora(bm, (a + fr + bx, a + fr + cm, a + ve + cm, a + ve + bx), -t)
        if i == NS - 1: quad_fora(bm, (b + fr + bx, b + fr + cm, b + ve + cm, b + ve + bx), t)
    me = bpy.data.meshes.new("Toldo_lona"); bm.to_mesh(me); bm.free(); me.materials.append(mat_l)
    me.update()
    ob = bpy.data.objects.new(f"Toldo_{L['casa']}_lona", me); col.objects.link(ob); ob.parent = e; ob.matrix_world = Matrix.Identity(4)
    bm = bmesh.new()
    tubo(bm, base + t * (-W / 2) + Vector((0, 0, 0.06)), base + t * (W / 2) + Vector((0, 0, 0.06)), 0.075)
    if na_marquise:   # cantoneiras presas na ponta da marquise
        for s_ in (-1, 1): caixa(bm, base + t * (s_ * (W / 2 - 0.25)) - Vector((0, 0, 0.06)), t * 0.04, d * 0.06, Vector((0, 0, 0.06)))
    fr = frente - Vector((0, 0, 0.05))
    caixa(bm, fr, t * (W / 2 + 0.03), d * 0.025, Vector((0, 0, 0.02)))
    for s in (-1, 1):
        a = base + t * (s * (W / 2 - 0.25)) - Vector((0, 0, 0.08)); b = fr + t * (s * (W / 2 - 0.25))
        tubo(bm, a, b, 0.02, 8); caixa(bm, a - d * 0.02, t * 0.05, d * 0.03, Vector((0, 0, 0.09)))
    me2 = bpy.data.meshes.new("Toldo_estrutura"); bm.to_mesh(me2); bm.free(); me2.materials.append(MAT_AL); me2.update()
    ob2 = bpy.data.objects.new(f"Toldo_{L['casa']}_estrutura", me2); col.objects.link(ob2); ob2.parent = e; ob2.matrix_world = Matrix.Identity(4)
    n += 1
print(f"toldos refeitos: {n} (lojas com marquise, sem toldo: {marq}) ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile()
w = bpy.context.window_manager.windows[0]; a_ = [xx for xx in w.screen.areas if xx.type == 'VIEW_3D'][0]; r_ = [xx for xx in a_.regions if xx.type == 'WINDOW'][0]
sp = a_.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a_, region=r_): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
Lg = max(lojas, key=lambda L: L["largura"]); Lp = sorted(lojas, key=lambda L: L["largura"])[len(lojas) // 3]
L9 = next((L for L in lojas if L["casa"] == "Casa_G129" and L["largura"] > 4), Lg)
foto("toldo2_g129.png", (L9["cx"], L9["parede"] + 1.5, L9["z"] - 0.8), 11, (0.2, 0.9, 0.2))
foto("toldo2_grande.png", (Lg["cx"], Lg["parede"] + 1.2, Lg["z"] - 0.4), 9, (-0.6, 0.75, 0.1))
foto("toldo2_grande2.png", (Lg["cx"], Lg["parede"] + 1.2, Lg["z"] - 0.2), 7, (0.1, 0.9, -0.15))
foto("toldo2_peq.png", (Lp["cx"], Lp["parede"] + 1, Lp["z"]), 7, (0.4, 0.8, 0.35))
foto("toldo2_rua.png", (0, 50, 3), 60, (0.1, 0.9, 0.35))
print("ok")
