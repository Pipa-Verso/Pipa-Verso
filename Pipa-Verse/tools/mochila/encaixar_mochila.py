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
# modelos com as alças em centenas de pedacinhos (montblank): alça = face preta/cinza escura na metade de trás (textura)
if MOCHILA in ("mochila_montblank",):
    import numpy as np
    for c in pecas:
        img = next((n.image for m in c.data.materials if m and m.node_tree for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        if img is None: continue
        w, h = img.size; px = np.array(img.pixels[:]).reshape(h, w, 4); uv = c.data.uv_layers.active.data
        tirar = set()
        for f in c.data.polygons:
            cs = [px[int(uv[li].uv.y * h) % h, int(uv[li].uv.x * w) % w, :3] for li in f.loop_indices]
            cor = np.mean(cs, axis=0); lum = 0.2126 * cor[0] + 0.7152 * cor[1] + 0.0722 * cor[2]
            if (f.center.y - mn.y) / (mx.y - mn.y) > 0.5 and cor.max() - cor.min() < 0.06 and lum < 0.12: tirar.add(f.index)
        bm = bmesh.new(); bm.from_mesh(c.data); bm.faces.ensure_lookup_table()
        bm2 = bm.copy(); bm2.faces.ensure_lookup_table()
        bmesh.ops.delete(bm2, geom=[f for f in bm2.faces if f.index not in tirar], context='FACES'); nova = bpy.data.meshes.new(c.name + "_alca"); bm2.to_mesh(nova); bm2.free()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index in tirar], context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(c.data); bm.free()
        for m in c.data.materials: nova.materials.append(m)
        oa = bpy.data.objects.new(c.name + "_ALCA_ORIGINAL", nova); col.objects.link(oa); alcas.append(oa)
for o in pecas + alcas: o.parent = raiz
for oa in alcas: oa.hide_set(True); oa.hide_render = True
print("alças originais separadas:", [(a.name, len(a.data.vertices)) for a in alcas])

# ---- alças em várias camadas (converse): peça com o mesmo contorno (lado × altura) de uma alça já separada também é
# alça; e as fitas/fivelas pequenas no pé da face de trás (onde a alça prende) também saem
if alcas and MOCHILA not in ("mochila_montblank",):
    caixas = []
    for oa in alcas:
        bm = bmesh.new(); bm.from_mesh(oa.data); bm.verts.ensure_lookup_table(); vis = set()
        for v in bm.verts:
            if v.index in vis: continue
            pilha = [v]; vis.add(v.index); comp = []
            while pilha:
                x = pilha.pop(); comp.append(x.co.copy())
                for e in x.link_edges:
                    y = e.other_vert(x)
                    if y.index not in vis: vis.add(y.index); pilha.append(y)
            if len(comp) > 50: caixas.append((min(p.x for p in comp), max(p.x for p in comp), min(p.z for p in comp), max(p.z for p in comp)))
        bm.free()
    def sobrepoe(a, b):
        ix = max(0, min(a[1], b[1]) - max(a[0], b[0])); iz = max(0, min(a[3], b[3]) - max(a[2], b[2]))
        return ix * iz / max(1e-9, (a[1] - a[0]) * (a[3] - a[2]))
    zpe = mn.z + (mx.z - mn.z) * 0.18
    for c in pecas:
        bm = bmesh.new(); bm.from_mesh(c.data); bm.verts.ensure_lookup_table(); vis = set(); tirar = []
        for v in bm.verts:
            if v.index in vis: continue
            pilha = [v]; vis.add(v.index); comp = []
            while pilha:
                x = pilha.pop(); comp.append(x)
                for e in x.link_edges:
                    y = e.other_vert(x)
                    if y.index not in vis: vis.add(y.index); pilha.append(y)
            ps = [x.co for x in comp]
            cx_ = (min(p.x for p in ps), max(p.x for p in ps), min(p.z for p in ps), max(p.z for p in ps))
            tras = (min(p.y for p in ps) - mn.y) / (mx.y - mn.y) > 0.55
            camada = tras and any(sobrepoe(cx_, k) > 0.6 and sobrepoe(k, cx_) > 0.6 for k in caixas)
            fivela = tras and len(comp) < 200 and max(p.z for p in ps) < zpe
            # kawaii: pontas de alça em pedacinhos (abas, fivelas, fio fino) no terço de trás, abaixo das orelhas
            if MOCHILA == "mochila_kawaii" and len(comp) < 130 and (min(p.y for p in ps) - mn.y) / (mx.y - mn.y) > 0.67                     and (max(p.z for p in ps) - mn.z) / (mx.z - mn.z) < 0.78: fivela = True
            if camada or fivela: tirar += comp
        if tirar:
            ids = {v.index for v in tirar}
            bm2 = bm.copy(); bm2.verts.ensure_lookup_table()
            bmesh.ops.delete(bm2, geom=[v for v in bm2.verts if v.index not in ids], context='VERTS')
            nova = bpy.data.meshes.new(c.name + "_camadas"); bm2.to_mesh(nova); bm2.free()
            bmesh.ops.delete(bm, geom=tirar, context='VERTS'); bm.to_mesh(c.data)
            for m in c.data.materials: nova.materials.append(m)
            oa = bpy.data.objects.new(c.name + "_CAMADA_ALCA_ORIGINAL", nova); col.objects.link(oa); oa.parent = raiz; oa.hide_set(True); oa.hide_render = True; alcas.append(oa)
            print("camadas/fivelas de alça separadas em", c.name, ":", len(tirar), "vértices")
        bm.free()

# ---- tamanho real e orientação: frente para trás do avatar (+Y), face das costas para o corpo
corpo_pts = [v.co for c in pecas for v in c.data.vertices]
mn = Vector((min(p.x for p in corpo_pts), min(p.y for p in corpo_pts), min(p.z for p in corpo_pts))); mx = Vector((max(p.x for p in corpo_pts), max(p.y for p in corpo_pts), max(p.z for p in corpo_pts)))
s = ALTURA / (mx.z - mn.z)
base = Matrix.Rotation(math.radians(180 + GIRO_Z), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mx.z)))
for c in pecas + alcas: c.data.transform(base)
# agora: topo do corpo da mochila em z=0, centrado em x,y; face das costas da mochila em −Y
# ---- lâminas finas soltas (resto de alça grudado no painel, kawaii): no lado do corpo, face cujo raio para dentro bate em
# outra face a menos de 6 mm (ou em nada) não é parede da mochila, é fita (mesma regra conferida em vermelho)
if MOCHILA in ("mochila_kawaii",):
    from mathutils.bvhtree import BVHTree as _B
    for c in pecas:
        me = c.data; ys = [v.co.y for v in me.vertices]; ya, yb_ = min(ys), max(ys)
        arvc = _B.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
        finas = set()
        for f in me.polygons:
            if (f.center.y - ya) / (yb_ - ya) > 0.45: continue
            h = arvc.ray_cast(f.center - f.normal * 0.0005, -f.normal, 0.3)
            if h[0] is None or h[3] < 0.006: finas.add(f.index)
        if finas:
            bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index in finas], context='FACES')
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(me); bm.free()
            print("lâminas finas (resto de alça) removidas em", c.name, ":", len(finas), "faces")
        # lascas que sobraram soltas (ilhas pequenas) no lado do corpo
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); vis = set(); tirar = []
        for v in bm.verts:
            if v.index in vis: continue
            pilha = [v]; vis.add(v.index); comp = []
            while pilha:
                x = pilha.pop(); comp.append(x)
                for e in x.link_edges:
                    y = e.other_vert(x)
                    if y.index not in vis: vis.add(y.index); pilha.append(y)
            if len(comp) < 60 and (min(x.co.y for x in comp) - ya) / (yb_ - ya) < 0.45: tirar += comp
        bmesh.ops.delete(bm, geom=tirar, context='VERTS'); bm.to_mesh(me); bm.free()
        print("lascas soltas removidas:", len(tirar), "vértices")
        # o que ainda sai do plano do painel (ajustado no miolo do painel) mais de 8 mm para o lado do corpo
        import numpy as np
        vv = [v.co.copy() for v in me.vertices]; ys = [p.y for p in vv]; ya, yb_ = min(ys), max(ys)
        xs = [p.x for p in vv]; zs = [p.z for p in vv]; xa, xb = min(xs), max(xs); za, zb_ = min(zs), max(zs)
        miolo = [p for p in vv if abs(p.x - (xa + xb) / 2) < 0.3 * (xb - xa) and za + 0.25 * (zb_ - za) < p.z < za + 0.75 * (zb_ - za)
                 and (p.y - ya) / (yb_ - ya) < 0.25]
        A = np.array([[1.0, p.z, p.x] for p in miolo]); Y = np.array([p.y for p in miolo])
        coef = np.linalg.lstsq(A, Y, rcond=None)[0]
        plano = lambda p: coef[0] + coef[1] * p.z + coef[2] * p.x
        bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        def limite(p):                                     # no pé (onde a alça era costurada) e no topo, 4 mm; no resto, 8 mm
            zr = (p.z - za) / (zb_ - za)
            return 0.004 if zr < 0.18 or zr > 0.85 else 0.008
        sai = [f for f in bm.faces if all(v.co.y < plano(v.co) - limite(v.co) for v in f.verts)]
        bmesh.ops.delete(bm, geom=sai, context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bm.to_mesh(me); bm.free()
        print("restos salientes ao painel removidos:", len(sai), "faces")
# liderpapel: as alças originais SÃO a parede de trás (não há painel por baixo). Painel novo (pedido do Eduardo, 05/10):
# corta a mochila num plano paralelo às costas a CORTE_PAINEL do lado do corpo (leva alças e pontas), guarda o que saiu
# como alça original (só para a cor), fecha o corte com face lisa (corte plano = contorno plano) e faz um acolchoado de
# 1 cm (inset + extrusão para o lado do corpo), na cor do painel medida na textura.
if MOCHILA == "mochila_liderpapel":
    import numpy as np
    CORTE_PAINEL = 0.056
    for c in list(pecas):
        me = c.data; y0_ = min(v.co.y for v in me.vertices); yc = y0_ + CORTE_PAINEL
        # cor do painel (faces logo atrás do corte) antes de cortar
        img = next((n.image for m in me.materials if m and m.node_tree for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        cor = np.array([0.93, 0.6, 0.62])
        if img is not None and me.uv_layers.active is not None:
            w_, h_ = img.size; px = np.array(img.pixels[:]).reshape(h_, w_, 4); uv = me.uv_layers.active.data
            am = [px[int(uv[li].uv.y * h_) % h_, int(uv[li].uv.x * w_) % w_, :3] for f in me.polygons if yc < f.center.y < yc + 0.03 for li in f.loop_indices]
            if am: cor = np.median(np.array(am), axis=0)
        # o que fica do lado do corpo vira "alça original" (escondida; só dá a cor das alças novas)
        bm2 = bmesh.new(); bm2.from_mesh(me); bm2.faces.ensure_lookup_table()
        bmesh.ops.delete(bm2, geom=[f for f in bm2.faces if f.calc_center_median().y > yc], context='FACES')
        nova = bpy.data.meshes.new(c.name + "_alca"); bm2.to_mesh(nova); bm2.free()
        for m in me.materials: nova.materials.append(m)
        oa = bpy.data.objects.new(c.name + "_ALCA_ORIGINAL", nova); col.objects.link(oa); oa.parent = raiz
        oa.hide_set(True); oa.hide_render = True; alcas.append(oa)
        # corte plano e fechamento
        bm = bmesh.new(); bm.from_mesh(me)
        geo = bm.verts[:] + bm.edges[:] + bm.faces[:]
        r = bmesh.ops.bisect_plane(bm, geom=geo, plane_co=Vector((0, yc, 0)), plane_no=Vector((0, 1, 0)), clear_inner=True)
        # contorno do corte (modelo fragmentado: a borda não fecha) → contorno externo dos pontos do corte, em x-z
        _zs = [v.co.z for v in bm.verts]; _za, _zb = min(_zs), max(_zs)
        pc = sorted({(round(v.co.x, 5), round(v.co.z, 5)) for v in bm.verts
                     if abs(v.co.y - yc) < 1e-4 and (v.co.z - _za) / (_zb - _za) < 0.86})          # sem a alça de mão do topo
        def _cross(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
        lo, hi = [], []
        for p in pc:
            while len(lo) >= 2 and _cross(lo[-2], lo[-1], p) <= 0: lo.pop()
            lo.append(p)
        for p in reversed(pc):
            while len(hi) >= 2 and _cross(hi[-2], hi[-1], p) <= 0: hi.pop()
            hi.append(p)
        casco = lo[:-1] + hi[:-1]
        # contorno mais denso (no máximo 1 cm entre pontos) para o acolchoado ficar redondo
        denso = []
        for i in range(len(casco)):
            a_, b_ = casco[i], casco[(i + 1) % len(casco)]
            n = max(1, int(((a_[0] - b_[0]) ** 2 + (a_[1] - b_[1]) ** 2) ** 0.5 / 0.01))
            denso += [(a_[0] + (b_[0] - a_[0]) * k / n, a_[1] + (b_[1] - a_[1]) * k / n) for k in range(n)]
        # borda lateral (costura): do contorno do painel até 2 cm para dentro da mochila, ligando às paredes dela
        vs_ = [bm.verts.new(Vector((x, yc, z))) for x, z in denso]
        atras = [bm.verts.new(Vector((x, yc + 0.02, z))) for x, z in denso]
        borda_f = []
        for i in range(len(vs_)):
            j = (i + 1) % len(vs_)
            borda_f.append(bm.faces.new((vs_[i], vs_[j], atras[j], atras[i])))
        tampa = bm.faces.new(vs_)
        tampa.normal_update()
        if tampa.normal.y > 0: tampa.normal_flip()                     # painel aponta para o corpo (−Y)
        cx_ = sum(x for x, z in denso) / len(denso); cz_ = sum(z for x, z in denso) / len(denso)
        for f_ in borda_f:
            f_.normal_update(); c_ = f_.calc_center_median()
            if f_.normal.dot(Vector((c_.x - cx_, 0, c_.z - cz_))) < 0: f_.normal_flip()   # borda aponta para fora
        tampas = [tampa] + borda_f
        lin = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in (float(t) for t in cor)]
        mP = bpy.data.materials.get("PAINEL_COR_" + MOCHILA) or bpy.data.materials.new("PAINEL_COR_" + MOCHILA); mP.use_nodes = True
        bsP = mP.node_tree.nodes.get("Principled BSDF"); bsP.inputs["Base Color"].default_value = (lin[0], lin[1], lin[2], 1); bsP.inputs["Roughness"].default_value = 0.5
        if mP.name not in [m.name for m in me.materials if m]: me.materials.append(mP)
        iP = [m.name if m else "" for m in me.materials].index(mP.name)
        for f in tampas: f.material_index = iP
        # acolchoado: a maior tampa ganha borda de 1,2 cm e o miolo avança 1 cm para o lado do corpo
        if tampas:
            grande = tampa
            ins = bmesh.ops.inset_region(bm, faces=[grande], thickness=0.012, depth=0.0)
            for f in ins["faces"]: f.material_index = iP
            for v in grande.verts: v.co.y -= 0.010
            # o miolo vira grade (triangulação boa) antes de avançar
            bmesh.ops.triangulate(bm, faces=[grande] + ins["faces"], quad_method='BEAUTY', ngon_method='BEAUTY')
        bm.normal_update(); bm.to_mesh(me); bm.free()
        print("painel novo:", len(tampas), "tampa(s); corte a", CORTE_PAINEL * 100, "cm; cor", [round(float(x), 3) for x in cor])
# resto de alça/fivela entre o painel das costas da mochila e o corpo (medido no histograma de profundidade)
CORTE = {"mochila_montblank": 0.11}.get(MOCHILA)
if CORTE:
    y0 = min(v.co.y for c in pecas for v in c.data.vertices)
    for c in pecas:
        bm = bmesh.new(); bm.from_mesh(c.data); bm.faces.ensure_lookup_table()
        fora = [f for f in bm.faces if all(v.co.y < y0 + CORTE and (MOCHILA == "mochila_montblank" or v.co.z < -0.05) for v in f.verts)]   # alça de mão do topo fica
        bm2 = bm.copy(); bm2.faces.ensure_lookup_table(); ids = {f.index for f in fora}
        bmesh.ops.delete(bm2, geom=[f for f in bm2.faces if f.index not in ids], context='FACES')
        nova = bpy.data.meshes.new(c.name + "_alca_resto"); bm2.to_mesh(nova); bm2.free()
        bmesh.ops.delete(bm, geom=fora, context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bm.to_mesh(c.data); bm.free()
        for m in c.data.materials: nova.materials.append(m)
        oa = bpy.data.objects.new(c.name + "_RESTO_ALCA_ORIGINAL", nova); col.objects.link(oa); oa.parent = raiz; oa.hide_set(True); oa.hide_render = True
        alcas.append(oa)
        print("resto de alça cortado:", len(fora), "faces")
    # tocos onde as alças prendiam (peças pequenas soltas no quarto de trás): saem também
    for c in pecas:
        bm = bmesh.new(); bm.from_mesh(c.data); bm.verts.ensure_lookup_table()
        # superfície do painel das costas: medida no centro da mochila (longe dos cantos onde ficam os tocos)
        xs = [v.co.x for v in bm.verts]; zs = [v.co.z for v in bm.verts]
        xc, zc, lx, lz = (min(xs) + max(xs)) / 2, (min(zs) + max(zs)) / 2, max(xs) - min(xs), max(zs) - min(zs)
        centro = sorted(v.co.y for v in bm.verts if abs(v.co.x - xc) < lx * 0.25 and abs(v.co.z - zc) < lz * 0.3)
        ylim = centro[max(0, len(centro) // 50)] - 0.006          # o que passa 6 mm do painel para o lado do corpo é toco
        vis = set(); tirar = []
        for v in bm.verts:
            if v.index in vis: continue
            pilha = [v]; vis.add(v.index); comp = []
            while pilha:
                x = pilha.pop(); comp.append(x)
                for e in x.link_edges:
                    y = e.other_vert(x)
                    if y.index not in vis: vis.add(y.index); pilha.append(y)
            if len(comp) < 400 and min(x.co.y for x in comp) < ylim: tirar += comp     # peça pequena que sai do painel
        bmesh.ops.delete(bm, geom=tirar, context='VERTS'); bm.to_mesh(c.data); bm.free()
        print("tocos de alça removidos:", len(tirar), "vértices")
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
    for p in corpo_pts:
        w = M @ p; loc, nrm, i, d = arv.find_nearest(w)
        if loc is None: continue
        sd = d if (w - loc).dot(nrm) >= 0 else -d
        pior = min(pior, sd)
    for p in painel:
        w = M @ p; loc, nrm, i, d = arv.find_nearest(w)
        if loc is not None: gaps.append(d if (w - loc).dot(nrm) >= 0 else -d)
    return pior, sum(gaps) / max(1, len(gaps))
melhor = None
for incl in range(-8, 7, 2):                                                      # pendurada: no máximo 8° para trás                                                     # + = fundo da mochila mais perto do corpo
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
