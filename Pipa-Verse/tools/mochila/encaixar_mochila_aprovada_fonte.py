# Tarefa 7 (05/10/2026): mochila encaixada no corpo do avatar Genies, no Blender (ao vivo, para aprovação).
# O CORPO da mochila é rígido (a malha original não deforma): só escala para tamanho real, gira com a frente para trás
# e encosta nas costas medindo na malha (BVH do corpo + rosto): nenhum ponto entra no corpo, folga mínima FOLGA,
# inclinação escolhida para a face das costas da mochila ficar o mais rente possível às costas (como pendurada).
# As alças originais (laços rígidos atrás) são separadas e escondidas; as novas vêm em alcas_mochila.py.
# Uso: MOCHILA = "mochila_azul_laranja" (global), roda pela fila tools/mochila/fila.
import bpy, bmesh, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
MOCHILA = globals().get("MOCHILA", "mochila_azul_laranja")
ALTURA = {"mochila_bat": 0.22, "mochila_kawaii": 0.30}.get(MOCHILA, 0.34)      # tamanho real de mochila infantil (m)
GIRO_Z = {"mochila_liderpapel": -90.0}.get(MOCHILA, 0.0)                         # frente do modelo para −Y (medido)
FOLGA = 0.003
TOPO_Z = 1.085                                                                    # topo do corpo da mochila: na altura do ombro
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["reacao_cambalear_APROVADA"]; sc.frame_set(0)
P = lambda b: G.matrix_world @ G.pose.bones[b].head
CX = P("Hips").x
orig = bpy.data.objects["MOCH_" + MOCHILA]

# ---- cópia de trabalho (o original fica na fileira de referência)
nome = "VEST_" + MOCHILA
velho = bpy.data.objects.get(nome)
if velho:
    for o in list(velho.children_recursive) + [velho]: bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections.get("MochilaVestida") or bpy.data.collections.new("MochilaVestida")
if col.name not in sc.collection.children: sc.collection.children.link(col)
raiz = bpy.data.objects.new(nome, None); col.objects.link(raiz)
pecas = []
for o in orig.children_recursive:
    if o.type != 'MESH': continue
    c = o.copy(); c.data = o.data.copy(); c.parent = None; col.objects.link(c)
    c.matrix_world = Matrix.Identity(4); c.data.transform(o.matrix_world)       # vértices já no mundo (com a escala real)
    pecas.append(c)
bpy.context.view_layer.update()
pts = [v.co for c in pecas for v in c.data.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
centro = (mn + mx) / 2
# ---- separa as alças originais: peças soltas na metade de trás, estreitas e altas
alcas = []
for c in pecas:
    bm = bmesh.new(); bm.from_mesh(c.data); bm.verts.ensure_lookup_table()
    vis = set(); tirar = []
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); comp = []
        while pilha:
            a = pilha.pop(); comp.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); pilha.append(b)
        ps = [a.co for a in comp]
        r0 = [(min(p[k] for p in ps) - mn[k]) / (mx[k] - mn[k]) for k in range(3)]
        r1 = [(max(p[k] for p in ps) - mn[k]) / (mx[k] - mn[k]) for k in range(3)]
        eixo_lado = 1 if GIRO_Z else 0; eixo_prof = 0 if GIRO_Z else 1
        trás = r0[eixo_prof] > 0.55 if not GIRO_Z else r1[eixo_prof] < 0.45
        if trás and (r1[eixo_lado] - r0[eixo_lado]) < 0.36 and (r1[2] - r0[2]) > 0.45 and len(comp) > 20: tirar += comp
    if tirar:
        geo = set(tirar)
        faces = [f for f in bm.faces if all(v in geo for v in f.verts)]
        nova = bpy.data.meshes.new(c.name + "_alca")
        bm2 = bm.copy(); bm2.verts.ensure_lookup_table()
        idx = {v.index for v in tirar}
        bmesh.ops.delete(bm2, geom=[v for v in bm2.verts if v.index not in idx], context='VERTS'); bm2.to_mesh(nova); bm2.free()
        bmesh.ops.delete(bm, geom=list(geo), context='VERTS'); bm.to_mesh(c.data)
        oa = bpy.data.objects.new(c.name + "_ALCA_ORIGINAL", nova); col.objects.link(oa)
        for s in c.data.materials: nova.materials.append(s)
        alcas.append(oa)
    bm.free()
for o in pecas + alcas: o.parent = raiz
for oa in alcas: oa.hide_set(True); oa.hide_render = True
print("alças originais separadas:", [(a.name, len(a.data.vertices)) for a in alcas])

# ---- tamanho real e orientação: frente para trás do avatar (+Y), face das costas para o corpo
corpo_pts = [v.co for c in pecas for v in c.data.vertices]
mn = Vector((min(p.x for p in corpo_pts), min(p.y for p in corpo_pts), min(p.z for p in corpo_pts))); mx = Vector((max(p.x for p in corpo_pts), max(p.y for p in corpo_pts), max(p.z for p in corpo_pts)))
s = ALTURA / (mx.z - mn.z)
base = Matrix.Rotation(math.radians(180 + GIRO_Z), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mx.z)))
for c in pecas + alcas: c.data.transform(base)
# agora: topo do corpo da mochila em z=0, centrado em x,y; face das costas da mochila em −Y
corpo_pts = [v.co.copy() for c in pecas for v in c.data.vertices]
ymin = min(p.y for p in corpo_pts)
painel = [p for p in corpo_pts if p.y < ymin + 0.03]                              # face que encosta nas costas

# ---- corpo do avatar (malha posada) para medir
dg = bpy.context.evaluated_depsgraph_get()
def malha(o):
    me = o.evaluated_get(dg).to_mesh(); vs = [o.matrix_world @ v.co for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]
    o.evaluated_get(dg).to_mesh_clear(); return vs, fs
vb, fb = malha(bpy.data.objects["Default"]); vr, fr = malha(bpy.data.objects["unified-face"])
arv = BVHTree.FromPolygons(vb + vr, fb + [tuple(len(vb) + i for i in f) for f in fr])
def avaliar(M):
    """menor distância (negativa = dentro) dos pontos da face das costas e de toda a mochila"""
    pior = 9.0; gaps = []
    for p in corpo_pts[::3]:
        w = M @ p; loc, nrm, i, d = arv.find_nearest(w)
        if loc is None: continue
        sd = d if (w - loc).dot(nrm) >= 0 else -d
        pior = min(pior, sd)
    for p in painel:
        w = M @ p; loc, nrm, i, d = arv.find_nearest(w)
        if loc is not None: gaps.append(d if (w - loc).dot(nrm) >= 0 else -d)
    return pior, sum(gaps) / max(1, len(gaps))
melhor = None
for incl in range(-16, 7, 2):                                                     # + = fundo da mochila mais perto do corpo
    R = Matrix.Rotation(math.radians(incl), 4, 'X')
    lo, hi = 0.0, 0.35                                                            # quanto a mochila avança para o corpo (−Y)
    longe = Vector((CX, P("Spine2").y + 0.45, TOPO_Z))
    for _ in range(22):
        mid = (lo + hi) / 2
        M = Matrix.Translation(longe - Vector((0, mid, 0))) @ R
        pior, _ = avaliar(M)
        if pior > FOLGA: lo = mid
        else: hi = mid
    M = Matrix.Translation(longe - Vector((0, lo, 0))) @ R
    pior, media = avaliar(M)
    if melhor is None or media < melhor[0]: melhor = (media, incl, M, pior)
media, incl, M, pior = melhor
for c in pecas + alcas: c.matrix_world = M
bpy.context.view_layer.update()
print(MOCHILA, "escala", round(s, 4), "inclinação", incl, "graus; folga mínima", round(pior * 1000, 1), "mm; folga média do painel", round(media * 1000, 1), "mm")
