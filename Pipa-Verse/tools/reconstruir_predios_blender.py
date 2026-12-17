# Reconstrução dos prédios (03/10/2026). Eduardo: "cada prédio em um grupo só: bloco, porta, janelas, laje, telhado e todos os
# detalhes, como uma construção real; recriar todos em vez de contornar". Para cada prédio (predio_api: planta/blocos nas
# propriedades do Empty), tudo é modelado do zero a partir dos blocos de colisão:
#   - corpo: uma caixa sólida por bloco grande (paredes+laje), com os vãos de portas/janelas CORTADOS (boolean) na parede;
#   - platibanda: blocos finos (0,1 m) viram muretas de concreto; laje: cinta de 0,25 m saindo 0,12 m no topo de cada corpo;
#   - cantos de pedra (quoins) alternados nas arestas verticais; moldura de pedra em volta de cada vão; soleira na porta;
#   - telhado: se a casa tinha telhado de telha, duas águas (25°) com beiral de 0,3 m sobre o corpo mais alto;
#   - portas/janelas (modelos GLB já posicionados), caixa d'água, escadas, toldo, ramais, grades/AC/corrimão pequenos
#     que estão dentro da planta: mantidos e pendurados no mesmo Empty. Resto das malhas antigas da casa: apagado.
# CASAS = None reconstrói todas; lista de nomes = só essas. Roda via tools/bl.sh.
import bpy, bmesh, os, math, time, collections, re
import numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
CASAS = globals().get("CASAS", None)
vl = bpy.context.view_layer; vl.update(); sc = bpy.context.scene
import json
AB = json.load(open(os.path.join(T, "aberturas.json"), encoding="utf-8"))

def material(nome, cor, rug=0.85):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; m.diffuse_color = (*cor, 1); return m
MAT_CONCRETO = material("Concreto_laje", (0.72, 0.70, 0.65)); MAT_PEDRA = bpy.data.materials.get("tri_pedra_ffffff_1_1_n") or material("Pedra_canto", (0.78, 0.74, 0.66))
MAT_TELHA = next((m for m in bpy.data.materials if m.name.startswith("tri_telha_ceramica")), None) or material("Telha_ceramica", (0.62, 0.32, 0.2))
MAT_FIBRO = next((m for m in bpy.data.materials if m.name.startswith("tri_telha_metal")), None) or material("Telha_fibro", (0.6, 0.6, 0.58))
MAT_MURETA = material("Mureta_reboco", (0.80, 0.78, 0.74)); MAT_INTERIOR = material("Interior_escuro", (0.05, 0.045, 0.04), 1.0)

def caixa_bm(bm, cx, cy, z0, z1, sx, sy, yaw, mat_idx=0):
    a = -math.radians(yaw); c, s = math.cos(a), math.sin(a)
    vs = []
    for dz in (z0, z1):
        for lx, ly in ((-sx / 2, -sy / 2), (sx / 2, -sy / 2), (sx / 2, sy / 2), (-sx / 2, sy / 2)):
            vs.append(bm.verts.new((cx + lx * c - ly * s, cy + lx * s + ly * c, dz)))
    for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        f = bm.faces.new([vs[i] for i in q]); f.material_index = mat_idx
def novo_obj(nome, bm, mats, col, pai):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    me.update(); me.validate()
    o = bpy.data.objects.new(nome, me); col.objects.link(o); o.parent = pai; o.matrix_world = Matrix.Identity(4); return o
def cor_casa(e):
    cores = collections.Counter(); tij = 0
    for c in e.children:
        if c.type != 'MESH': continue
        m = re.search(r"_Paredes_([0-9a-f]{6})", c.name)
        if m: cores[m.group(1)] += len(c.data.polygons)
        if "_Tijolo" in c.name: tij += len(c.data.polygons)
    if cores and cores.most_common(1)[0][1] >= tij:
        h = cores.most_common(1)[0][0]; mm = next((m for m in bpy.data.materials if m.name.startswith("tri_reboco_" + h)), None)
        return mm or material("Reboco_" + h, tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)))
    mm = next((m for m in bpy.data.materials if m.name.startswith("tri_tijolo")), None)
    return mm or material("Tijolo", (0.62, 0.33, 0.22))

MANTER = ("_Janela_", "_Porta", "_PortaSacada_", "_CaixaDagua", "_EscadaMao_", "_EscadaLaje_", "_EscadaFerro_", "_VaoMureta_", "Ramal_", "Toldo_", "_Interior_")
PEQUENOS = ("_Liso", "_Metal", "_Detalhe")      # grades, AC, corrimão: ficam se estiverem dentro da planta
n_rec = 0; stats = collections.Counter()
for p in predios():
    if CASAS and p["nome"] not in CASAS: continue
    e = p["e"]; col = p["col"]; bl = p["blocos"]; mat_par = cor_casa(e)
    tinha_telha = any(c.type == 'MESH' and "_Telhado" in c.name and any(m and "ceramica" in m.name for m in c.data.materials) for c in e.children)
    tinha_fibro = any(c.type == 'MESH' and "_Telhado" in c.name and any(m and "metal" in m.name for m in c.data.materials) for c in e.children)
    # 1) apaga malhas antigas (menos as que ficam)
    for c in list(e.children_recursive):
        if c.type != 'MESH': continue
        if any(k in c.name for k in MANTER) or c.data.name.startswith(("AbGLB_", "CaixaGLB")): continue
        if any(k in c.name for k in PEQUENOS):
            pts = [c.matrix_world @ Vector(v) for v in c.bound_box]
            if p["x0"] - 0.4 <= min(q.x for q in pts) and max(q.x for q in pts) <= p["x1"] + 0.4 and p["y0"] - 0.4 <= min(q.y for q in pts) and max(q.y for q in pts) <= p["y1"] + 0.4 and len(c.data.polygons) < 400: continue
        bpy.data.objects.remove(c)
    grandes = [b for b in bl if min(b["sx"], b["sz"]) > 0.3 and b["sy"] > 0.5]; finos = [b for b in bl if min(b["sx"], b["sz"]) <= 0.3 or b["sy"] <= 0.5]
    # 2) corpo sólido por bloco grande
    bm = bmesh.new()
    for b in grandes: caixa_bm(bm, b["x"], b["z"], b["y"] - b["sy"] / 2, b["y"] + b["sy"] / 2, b["sx"], b["sz"], b["yaw"], 0)
    corpo = novo_obj(p["nome"] + "_Corpo", bm, [mat_par], col, e)
    # 3) vãos: cutters (boolean difference)
    abs_ = [a for a in AB if a["casa"] == p["nome"] or a["casa"] + "b" == p["nome"]]
    bmc = bmesh.new(); nv = 0
    for a in abs_:
        fino = 0 if a["eixo"] == "x" else 1; w = a["largura"] + 0.04; h = a["altura"] + 0.04
        sx, sy = (1.2, w) if fino == 0 else (w, 1.2)
        caixa_bm(bmc, a["cx"], a["cy"], a["cz"] - h / 2, a["cz"] + h / 2, sx, sy, 0.0, 0); nv += 1
    if nv:
        cut = novo_obj("tmp_cut", bmc, [], col, None)
        mod = corpo.modifiers.new("vaos", 'BOOLEAN'); mod.operation = 'DIFFERENCE'; mod.object = cut; mod.solver = 'EXACT'
        with bpy.context.temp_override(object=corpo, active_object=corpo, selected_objects=[corpo]):
            bpy.ops.object.modifier_apply(modifier="vaos")
        bpy.data.objects.remove(cut)
    else: bmc.free()
    # 4) laje (cinta) + platibanda/muretas + cantos de pedra + molduras + soleiras + telhado
    bm = bmesh.new(); mats = [MAT_CONCRETO, MAT_MURETA, MAT_PEDRA, MAT_INTERIOR]
    for b in grandes:
        zt = b["y"] + b["sy"] / 2
        caixa_bm(bm, b["x"], b["z"], zt - 0.25, zt + 0.02, b["sx"] + 0.24, b["sz"] + 0.24, b["yaw"], 0)          # cinta da laje
        a = -math.radians(b["yaw"]); c_, s_ = math.cos(a), math.sin(a); z0 = b["y"] - b["sy"] / 2
        for lx, ly in ((-b["sx"] / 2, -b["sz"] / 2), (b["sx"] / 2, -b["sz"] / 2), (b["sx"] / 2, b["sz"] / 2), (-b["sx"] / 2, b["sz"] / 2)):   # quoins (6 cm salientes)
            k = 0; z = z0 + 0.1
            while z + 0.45 < zt - 0.3:
                qx, qy = (0.62, 0.36) if k % 2 == 0 else (0.36, 0.62)
                ox = lx - math.copysign(qx / 2 - 0.06, lx); oy = ly - math.copysign(qy / 2 - 0.06, ly)
                caixa_bm(bm, b["x"] + ox * c_ - oy * s_, b["z"] + ox * s_ + oy * c_, z, z + 0.42, qx, qy, b["yaw"], 2); z += 0.6; k += 1
    for b in finos: caixa_bm(bm, b["x"], b["z"], b["y"] - b["sy"] / 2, b["y"] + b["sy"] / 2, max(b["sx"], 0.12), max(b["sz"], 0.12), b["yaw"], 1)
    for a in abs_:   # moldura de pedra 12 cm em volta do vão, saindo 6 cm; soleira na porta
        fino = 0 if a["eixo"] == "x" else 1; w = a["largura"] + 0.04; h = a["altura"] + 0.04; f = a["fora"]
        cx, cy = a["cx"], a["cy"]
        if fino == 0: cx += f * 0.03
        else: cy += f * 0.03
        esp = 0.14; sx, sy = (esp, w + 0.3) if fino == 0 else (w + 0.3, esp)
        caixa_bm(bm, cx, cy, a["cz"] + h / 2, a["cz"] + h / 2 + 0.15, sx, sy, 0.0, 2)                                         # verga
        if a["tipo"] == "janela": caixa_bm(bm, cx, cy, a["cz"] - h / 2 - 0.12, a["cz"] - h / 2, sx, sy, 0.0, 2)                # peitoril
        else:
            sxs, sys = (0.5, w + 0.3) if fino == 0 else (w + 0.3, 0.5)
            caixa_bm(bm, cx + (f * 0.2 if fino == 0 else 0), cy + (f * 0.2 if fino == 1 else 0), a["cz"] - h / 2 - 0.1, a["cz"] - h / 2 + 0.02, sxs, sys, 0.0, 0)   # soleira
        # fundo escuro do vão (interior), 30 cm para dentro da parede
        bx, by = (a["cx"] - f * 0.30, a["cy"]) if fino == 0 else (a["cx"], a["cy"] - f * 0.30)
        caixa_bm(bm, bx, by, a["cz"] - h / 2 + 0.01, a["cz"] + h / 2 - 0.01, (0.04, w - 0.02) [0] if fino == 0 else w - 0.02, (w - 0.02) if fino == 0 else 0.04, 0.0, 3)
        for lado in (-1, 1):   # ombreiras
            ox = lado * (w / 2 + 0.075); sxo, syo = (esp, 0.15) if fino == 0 else (0.15, esp)
            caixa_bm(bm, cx + (ox if fino == 1 else 0), cy + (ox if fino == 0 else 0), a["cz"] - h / 2, a["cz"] + h / 2, sxo, syo, 0.0, 2)
    novo_obj(p["nome"] + "_Detalhes", bm, mats, col, e)
    if tinha_telha or tinha_fibro:
        top = max(grandes, key=lambda b: b["y"] + b["sy"] / 2); zt = top["y"] + top["sy"] / 2 + 0.02
        bm = bmesh.new(); a = -math.radians(top["yaw"]); c_, s_ = math.cos(a), math.sin(a)
        sx, sy = top["sx"] + 0.6, top["sz"] + 0.6; alt = min(sx, sy) / 2 * math.tan(math.radians(25))
        def W(lx, ly, z): return bm.verts.new((top["x"] + lx * c_ - ly * s_, top["z"] + lx * s_ + ly * c_, z))
        if sx >= sy:   # cumeeira ao longo de X
            v = [W(-sx/2, -sy/2, zt), W(sx/2, -sy/2, zt), W(sx/2, sy/2, zt), W(-sx/2, sy/2, zt), W(-sx/2, 0, zt + alt), W(sx/2, 0, zt + alt)]
            for q in ((0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4), (0, 3, 2, 1)): bm.faces.new([v[i] for i in q])
        else:
            v = [W(-sx/2, -sy/2, zt), W(sx/2, -sy/2, zt), W(sx/2, sy/2, zt), W(-sx/2, sy/2, zt), W(0, -sy/2, zt + alt), W(0, sy/2, zt + alt)]
            for q in ((1, 2, 5, 4), (3, 0, 4, 5), (0, 1, 4), (2, 3, 5), (0, 3, 2, 1)): bm.faces.new([v[i] for i in q])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        novo_obj(p["nome"] + "_Telhado", bm, [MAT_TELHA if tinha_telha else MAT_FIBRO], col, e)
    n_rec += 1; stats["vãos"] += nv; stats["corpos"] += len(grandes); stats["muretas"] += len(finos); stats["telhados"] += int(tinha_telha or tinha_fibro)
vl.update()
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print(f"prédios reconstruídos: {n_rec} {dict(stats)} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
