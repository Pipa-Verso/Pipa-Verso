import os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
p = "gerar_praca.py"; s = open(p, encoding="utf-8").read()

def r(a, b, cnt=1):
    global s
    assert s.count(a) == cnt, (a[:80], s.count(a)); s = s.replace(a, b)

r('''def V(x, y): return Vector((x, y))
''', '''def V(x, y): return Vector((x, y))

BOWL = (-114.0, 66.0, 6.2, 1.35)      # centro x, y, raio, esticamento em X (pista de skate)

def loop_bowl(n=48):
    bx, by, R, esx = BOWL
    return [V(bx + R * math.cos(2 * math.pi * i / n) * esx, by + R * math.sin(2 * math.pi * i / n)) for i in range(n)]

def face_com_furos(m, contorno, furos, z, mt):
    """face plana com buracos (triangle_fill do bmesh), normal para cima."""
    bm = bmesh.new(); arestas = []
    for loop in [contorno] + furos:
        vs = [bm.verts.new((p.x, p.y, z)) for p in loop]
        for i in range(len(vs)): arestas.append(bm.edges.new((vs[i], vs[(i + 1) % len(vs)])))
    bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=arestas)
    for f in bm.faces:
        if f.normal.z < 0: f.normal_flip()
    bm.verts.index_update()
    m.add([tuple(v.co) for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], mt)
    bm.free()

def auto_intersecta(pts):
    n = len(pts)
    def cr(a, b, c): return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        for j in range(i + 2, n):
            if i == 0 and j == n - 1: continue
            c, d = pts[j], pts[(j + 1) % n]
            if cr(a, b, c) * cr(a, b, d) < 0 and cr(c, d, a) * cr(c, d, b) < 0: return True
    return False

def simplificar(pts, tol):
    def dp(p):
        if len(p) < 3: return p
        a, b = p[0], p[-1]; ab = b - a; Lg = ab.length
        dist = [((q - a).length if Lg == 0 else abs(ab.x * (q.y - a.y) - ab.y * (q.x - a.x)) / Lg) for q in p]
        i = max(range(len(p)), key=lambda k: dist[k])
        return dp(p[:i + 1])[:-1] + dp(p[i:]) if dist[i] > tol else [a, b]
    k = len(pts) // 2
    return dp(pts[:k + 1])[:-1] + dp(pts[k:] + [pts[0]])[:-1]
''')
r('''    m = Malha(); m.prisma([V(-LIMX, -LIMY), V(LIMX, -LIMY), V(LIMX, LIMY), V(-LIMX, LIMY)], -0.3, Z_ASF, M("asfalto"), tampa_baixo=False)
    m.objeto("Asfalto_ruas", col)''', '''    m = Malha(); face_com_furos(m, [V(-LIMX, -LIMY), V(LIMX, -LIMY), V(LIMX, LIMY), V(-LIMX, LIMY)], [loop_bowl()], Z_ASF, M("asfalto"))
    m.objeto("Asfalto_ruas", col)''')
r('''def bloco_calcada(m, x0, x1, y0, y1, r, mt_topo):
    pts = rect_arred(x0, x1, y0, y1, r, 6)
    m.prisma(pts, Z_ASF - 0.05, Z_CALC, M("meiofio"), m_topo=mt_topo, tampa_baixo=False)''', '''def bloco_calcada(m, x0, x1, y0, y1, r, mt_topo, furos=()):
    pts = rect_arred(x0, x1, y0, y1, r, 6)
    if furos:
        n0 = len(m.f)
        m.prisma(pts, Z_ASF - 0.05, Z_CALC, M("meiofio"), tampa_baixo=False)
        m.f.pop(n0); m.fm.pop(n0)            # tira a tampa de cima do prisma e refaz com furo
        face_com_furos(m, anti_horario(pts), list(furos), Z_CALC, mt_topo)
    else:
        m.prisma(pts, Z_ASF - 0.05, Z_CALC, M("meiofio"), m_topo=mt_topo, tampa_baixo=False)''')
r('''    m = Malha(); bloco_calcada(m, PX0, PX1, PY0, PY1, 4.0, M("piso")); m.objeto("Praca_piso", col)''',
  '''    m = Malha(); bloco_calcada(m, PX0, PX1, PY0, PY1, 4.0, M("piso"), furos=[loop_bowl()]); m.objeto("Praca_piso", col)''')
r('''    m = Malha(); m.prisma(contorno, Z_CALC - 0.05, zd, M("skate"), tampa_baixo=True)
    deck = m.objeto("Skate_deck", col, pivo=(cx, cy, Z_CALC), parent=e)
    BX, BY, R, ESX = -114.0, 66.0, 6.2, 1.35
    cut = Malha(); cut.cilindro(0, 0, -3.0, R, 4.0, M("skate"), n=48)
    co = cut.objeto("_cortador", col); co.location = (BX, BY, 0); co.scale = (ESX, 1, 1)
    bpy.context.view_layer.update(); aplicar_bool(deck, co); bpy.data.objects.remove(co, do_unlink=True)''', '''    m = Malha(); m.prisma(contorno, Z_CALC - 0.05, zd, M("skate"), tampa_baixo=False)
    m.f.pop(0); m.fm.pop(0)
    face_com_furos(m, anti_horario(contorno), [loop_bowl()], zd, M("skate"))
    m.objeto("Skate_deck", col, pivo=(cx, cy, Z_CALC), parent=e)
    BX, BY, R, ESX = BOWL''')
r('''        pts = chaikin(pts, 2)
        # remove pontos quase repetidos''', '''        pts = simplificar(pts, 0.55)
        if len(pts) < 3: continue
        pts = chaikin(anti_horario(pts), 3)
        # remove pontos quase repetidos''')
r('''    for n, pts in enumerate(polys):
        inner = offset_poly(pts, -0.22)
        m = Malha(); k = len(pts)
        for i in range(k):
            j = (i + 1) % k
            m.add([(pts[i].x, pts[i].y, Z_CALC - 0.02), (pts[j].x, pts[j].y, Z_CALC - 0.02), (pts[j].x, pts[j].y, Z_CALC + 0.30), (pts[i].x, pts[i].y, Z_CALC + 0.30)], [(0, 1, 2, 3)], M("pedra"))
            m.add([(pts[i].x, pts[i].y, Z_CALC + 0.30), (pts[j].x, pts[j].y, Z_CALC + 0.30), (inner[j].x, inner[j].y, Z_CALC + 0.30), (inner[i].x, inner[i].y, Z_CALC + 0.30)], [(0, 1, 2, 3)], M("pedra"))
            m.add([(inner[i].x, inner[i].y, Z_CALC + 0.30), (inner[j].x, inner[j].y, Z_CALC + 0.30), (inner[j].x, inner[j].y, Z_CALC + 0.24), (inner[i].x, inner[i].y, Z_CALC + 0.24)], [(0, 1, 2, 3)], M("pedra_escura"))
        ngon_tri(m, inner, Z_CALC + 0.24, M("grama"))''', '''    sem_borda = 0
    for n, pts in enumerate(polys):
        inner = offset_poly(pts, -0.20)
        ok = area(inner) > 2 and not auto_intersecta(inner)
        m = Malha(); k = len(pts)
        for i in range(k):
            j = (i + 1) % k
            m.add([(pts[i].x, pts[i].y, Z_CALC - 0.02), (pts[j].x, pts[j].y, Z_CALC - 0.02), (pts[j].x, pts[j].y, Z_CALC + 0.30), (pts[i].x, pts[i].y, Z_CALC + 0.30)], [(0, 1, 2, 3)], M("pedra"))
            if ok:
                m.add([(pts[i].x, pts[i].y, Z_CALC + 0.30), (pts[j].x, pts[j].y, Z_CALC + 0.30), (inner[j].x, inner[j].y, Z_CALC + 0.30), (inner[i].x, inner[i].y, Z_CALC + 0.30)], [(0, 1, 2, 3)], M("pedra"))
                m.add([(inner[i].x, inner[i].y, Z_CALC + 0.30), (inner[j].x, inner[j].y, Z_CALC + 0.30), (inner[j].x, inner[j].y, Z_CALC + 0.24), (inner[i].x, inner[i].y, Z_CALC + 0.24)], [(0, 1, 2, 3)], M("pedra_escura"))
        if ok: ngon_tri(m, inner, Z_CALC + 0.24, M("grama"))
        else: ngon_tri(m, pts, Z_CALC + 0.30, M("grama")); sem_borda += 1''')
r('''    print("canteiros:", len(polys))''', '''    print("canteiros:", len(polys), "| sem borda interna (contorno estreito):", sem_borda)''')
r('''        e_palm = any((p - q).length < 5 for q in palm)
        d = t["copa"]
        if e_palm:
            ob = palmeira(f"Palmeira_{n_arv + 1:03d}", p, col, h=rng.uniform(7.0, 9.5))
        elif d >= 8.0:
            ob = inst(f"Arvore_{n_arv + 1:03d}", "LIB_Arvore_B", p, col, h=min(12.5, max(8.0, d * 1.25)))
        elif d >= 5.5:
            ob = inst(f"Arvore_{n_arv + 1:03d}", rng.choice(["LIB_Arvore_A", "LIB_Arvore_B", "LIB_Arvore_Willow"]), p, col, h=rng.uniform(6.5, 9.0))
        else:
            ob = inst(f"Arvore_{n_arv + 1:03d}", "LIB_Arvore_A", p, col, h=rng.uniform(5.5, 6.8))''', '''        e_palm = any((p - q).length < 5 for q in palm)
        d = t["copa"]
        if e_palm:
            ob = palmeira(f"Palmeira_{n_arv + 1:03d}", p, col, h=rng.uniform(7.0, 9.5))
        else:
            ob = arvore_copa(f"Arvore_{n_arv + 1:03d}", p, col, d)''')
r('''PALMEIRAS_PX = [''', '''TONS = ["", "_claro", "_escuro"]

def arvore_copa(nome, p, col, copa, parent=None):
    """árvore de copa densa do jogo (arvore_media/media2/grande do 02_correcoes); escala pela copa medida na vista de cima."""
    base = "LIB_Arvore_grande" if copa >= 9.5 else rng.choice(["LIB_Arvore_media", "LIB_Arvore_media2"])
    lib = base + rng.choice(TONS)
    larg = max(bpy.data.objects[base].dimensions.x, bpy.data.objects[base].dimensions.y)
    esc = min(2.6, max(1.15, copa / larg))
    ob = inst(nome, lib, p, col, parent=parent); ob.scale = (esc,) * 3
    return ob

PALMEIRAS_PX = [''')
r('''    L.lib_palmeiras()
    # banco de praça''', '''    lib_arvores_jogo(lib)
    L.lib_palmeiras()
    # banco de praça''')
r('''def carregar_alturas():''', '''def lib_arvores_jogo(lib):
    grupos = {"LIB_Arvore_media": ["Object_0", "Object_1"], "LIB_Arvore_media2": ["Object_4.004", "Object_6.002"],
              "LIB_Arvore_grande": ["Folhas01_Folhas01_0", "Tronco_Tronco_0"]}
    falta = {k: v for k, v in grupos.items() if not bpy.data.objects.get(k)}
    if falta:
        with bpy.data.libraries.load(L.REF, link=False) as (src, dst):
            dst.objects = [n for g in falta.values() for n in g if n in src.objects]
        bpy.context.view_layer.update()
        for novo, nomes in falta.items():
            bm = bmesh.new(); mats = []
            for n in nomes:
                o = bpy.data.objects.get(n)
                if o is None: print("FALTA", n); continue
                me = o.data.copy(); me.transform(o.matrix_world); off = len(mats)
                mats += list(me.materials)
                for pl in me.polygons: pl.material_index += off
                bm.from_mesh(me); bpy.data.meshes.remove(me)
            me = bpy.data.meshes.new(novo); bm.to_mesh(me); bm.free()
            for mt in mats: me.materials.append(mt)
            vs = [v.co for v in me.vertices]
            mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
            me.transform(Matrix.Translation(-Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))))
            ob = bpy.data.objects.new(novo, me); lib.objects.link(ob); LIB_H[novo] = mx.z - mn.z
        for o in list(bpy.data.objects):
            if not o.users_collection: bpy.data.objects.remove(o)
    # cor de pré-visualização (no Unity o material é reaproveitado pelo nome) + 2 tons extras de copa
    tons = {"": "#4f8a2c", "_claro": "#6ea83a", "_escuro": "#3b6f25"}
    for base in grupos:
        src = bpy.data.objects.get(base)
        if src is None: continue
        for mt in src.data.materials:
            if mt is None: continue
            eh_folha = "olha" in mt.name
            cor = cor_srgb(tons[""] if eh_folha else "#6b4a2b")
            mt.diffuse_color = (*cor, 1.0)
            if mt.use_nodes and mt.node_tree.nodes.get("Principled BSDF") and not any(nd.type == 'TEX_IMAGE' for nd in mt.node_tree.nodes):
                mt.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*cor, 1.0)
        for tom in ("_claro", "_escuro"):
            n = base + tom
            if bpy.data.objects.get(n): continue
            me = src.data.copy(); me.name = n
            folha = mat("Copa_verde" + tom, cor_srgb(tons[tom]), rough=0.9)
            for i, mt in enumerate(me.materials):
                if mt and "olha" in mt.name: me.materials[i] = folha
            ob = bpy.data.objects.new(n, me); lib.objects.link(ob); LIB_H[n] = LIB_H.get(base, src.dimensions.z)

def carregar_alturas():''')
open(p, "w", encoding="utf-8").write(s)

q = "praca_lib.py"; t = open(q, encoding="utf-8").read()
a = "sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = True; sh.show_cavity = False"
assert t.count(a) == 1
t = t.replace(a, "sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = True; sh.cavity_type = 'WORLD'")
open(q, "w", encoding="utf-8").write(t)
print("patch ok")
