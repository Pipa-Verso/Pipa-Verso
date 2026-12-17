# Gerador da Praça do Vento (Reelo City, área 2) — roda DENTRO do Blender aberto (fila tools/praca_vento/fila).
# Fonte da implantação: vista superior aprovada (HTML, imagem 0) → tools/praca_vento/planta.py → gerado/planta.json.
# Escala 0,22 m/px: quarteirão da praça 292,6 × 170,3 m; travessia sul→norte rua a rua ≈ 175 m ≈ 87 s andando (Jogador.andar 2,0 m/s).
# Medidas de interação = cenarios/novo_mapa/02_correcoes_0310.blend: degrau espelho 0,1875 / piso 0,27, porta 1,21 × 2,27,
# janela 1,2 × 1,15, poste de rua 9 m, calçada sobre asfalto (+0,08), assento dos NPCs a 0,48 m (JogoCenasLoja), stepOffset 0,20.
# Eixos: X = leste (direita da vista de cima), Y = norte (topo da imagem), Z = altura. Cada etapa apaga e refaz só a sua coleção.
import bpy, bmesh, math, random, json, os
from mathutils import Vector, Matrix
import praca_lib as L
from praca_lib import (Malha, M, mat, cor_srgb, colecao, empty, inst, banco, poste, mesa_bancos, palmeira, arbusto_proc,
                       offset_poly, anti_horario, dentro, dist_poly, chaikin, rect_arred, area, LIB_H)

ESPELHO, PISO = 0.1875, 0.27
ASSENTO = 0.48
Z_ASF, Z_CALC = 0.02, 0.10
Z_CAMPO = Z_CALC + 2 * ESPELHO          # platô do campão: 2 degraus acima do passeio
RUA, CALC, LOTE = 9.0, 3.0, 14.0
P = json.load(open(os.path.join(L.GER, "planta.json"), encoding="utf-8"))
PX0, PX1, PY0, PY1 = P["praca"]["x0"], P["praca"]["x1"], P["praca"]["y0"], P["praca"]["y1"]
YN, YS = PY1 + RUA / 2, PY0 - RUA / 2           # eixos das ruas norte/sul
XW, XE = PX0 - RUA / 2, PX1 + RUA / 2           # eixos das ruas oeste/leste
LIMX, LIMY = PX1 + RUA + CALC + LOTE + 12.0, PY1 + RUA + CALC + LOTE + 12.0
TRANSV = {"N": -7.0, "S": -8.0, "W": 11.0, "E": 18.0}   # ruas que saem do contorno (prontas para outros bairros)
C = {k: v for k, v in P["construcoes"].items()}
rng = random.Random(21)

def V(x, y): return Vector((x, y))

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

def limpar(nome):
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.all_objects): bpy.data.objects.remove(o, do_unlink=True)
        for ch in list(c.children_recursive): bpy.data.collections.remove(ch)
        bpy.data.collections.remove(c)
    for me in list(bpy.data.meshes):
        if me.users == 0: bpy.data.meshes.remove(me)

def col_raiz(nome):
    limpar(nome); return colecao(nome)

def campao_poly():
    return anti_horario([V(x, y) for x, y in P["campao"]])

def ngon_tri(m, pts, z, mt, para_cima=True):
    """face plana côncava: preenchimento restrito à borda (triangle_fill), normal para cima."""
    face_com_furos(m, list(pts), [], z, mt)

def caixa_xy(m, x0, x1, y0, y1, z0, z1, mt):
    x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); z0, z1 = sorted((z0, z1))
    m.caixa((x0 + x1) / 2, (y0 + y1) / 2, z0, x1 - x0, y1 - y0, z1 - z0, mt)

def parede(m, eixo, pos, a, b, z0, z1, esp, vaos, m_ext, m_int, ext_pos=True, vidro=True):
    """parede reta: eixo 'x' (corre em X, fica em y=pos) ou 'y' (corre em Y, x=pos). Duas metades (fora/dentro) com
    materiais próprios. vaos = [(s0, s1, zb, zt)] buracos reais (portas/janelas)."""
    cortes = sorted(set([a, b] + [v for s0, s1, _, _ in vaos for v in (s0, s1)]))
    for half, mt in ((1, m_ext), (-1, m_int)):
        sgn = half if ext_pos else -half
        q0, q1 = (pos, pos + sgn * esp / 2) if sgn > 0 else (pos + sgn * esp / 2, pos)
        for i in range(len(cortes) - 1):
            s0, s1 = cortes[i], cortes[i + 1]
            if s1 <= a or s0 >= b: continue
            sm = (s0 + s1) / 2; zs = [(z0, z1)]
            for v0, v1, zb, zt in vaos:
                if v0 <= sm <= v1:
                    novo = []
                    for za, zb_ in zs:
                        if zb > za: novo.append((za, min(zb, zb_)))
                        if zt < zb_: novo.append((max(zt, za), zb_))
                    zs = [z for z in novo if z[1] - z[0] > 1e-3]
            for za, zb_ in zs:
                if eixo == 'x': caixa_xy(m, s0, s1, q0, q1, za, zb_, mt)
                else: caixa_xy(m, q0, q1, s0, s1, za, zb_, mt)
    if vidro:   # vidro no meio da parede, só nos vãos de janela (peitoril acima do piso)
        for v0, v1, zb, zt in vaos:
            if zb - z0 < 0.3: continue
            if eixo == 'x': caixa_xy(m, v0, v1, pos - 0.02, pos + 0.02, zb, zt, M("vidro")); caixa_xy(m, v0 - 0.05, v1 + 0.05, pos - esp / 2 - 0.06, pos + esp / 2 + 0.06, zb - 0.06, zb, M("laje"))
            else: caixa_xy(m, pos - 0.02, pos + 0.02, v0, v1, zb, zt, M("vidro")); caixa_xy(m, pos - esp / 2 - 0.06, pos + esp / 2 + 0.06, v0 - 0.05, v1 + 0.05, zb - 0.06, zb, M("laje"))

def telhado_4aguas(m, x0, x1, y0, y1, z, beiral, incl, mt, m_forro=None):
    """telhado de 4 águas (cumeeira no eixo maior)."""
    x0 -= beiral; x1 += beiral; y0 -= beiral; y1 += beiral
    w, d = x1 - x0, y1 - y0; h = min(w, d) / 2 * incl
    if w >= d:
        c0 = (x0 + d / 2, (y0 + y1) / 2, z + h); c1 = (x1 - d / 2, (y0 + y1) / 2, z + h)
    else:
        c0 = ((x0 + x1) / 2, y0 + w / 2, z + h); c1 = ((x0 + x1) / 2, y1 - w / 2, z + h)
    A, B, Cc, D = (x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)
    if w >= d: faces = [(A, B, c1, c0), (B, Cc, c1), (Cc, D, c0, c1), (D, A, c0)]
    else: faces = [(A, B, c0), (B, Cc, c1, c0), (Cc, D, c1), (D, A, c0, c1)]
    for f in faces:
        m.add(list(f), [tuple(range(len(f)))], mt)
    m.add([A, B, Cc, D], [(3, 2, 1, 0)], m_forro or M("madeira"))

def telhado_2aguas(m, x0, x1, y0, y1, z, beiral, incl, mt, eixo='x', m_oitao=None):
    x0 -= beiral; x1 += beiral; y0 -= beiral; y1 += beiral
    if eixo == 'x':
        h = (y1 - y0) / 2 * incl; yc = (y0 + y1) / 2
        m.add([(x0, y0, z), (x1, y0, z), (x1, yc, z + h), (x0, yc, z + h)], [(0, 1, 2, 3)], mt)
        m.add([(x1, y1, z), (x0, y1, z), (x0, yc, z + h), (x1, yc, z + h)], [(0, 1, 2, 3)], mt)
        for x in (x0 + beiral, x1 - beiral):
            m.add([(x, y0 + beiral, z), (x, y1 - beiral, z), (x, yc, z + h)], [(0, 1, 2), (2, 1, 0)], m_oitao or mt)
    else:
        h = (x1 - x0) / 2 * incl; xc = (x0 + x1) / 2
        m.add([(x1, y0, z), (x1, y1, z), (xc, y1, z + h), (xc, y0, z + h)], [(0, 1, 2, 3)], mt)
        m.add([(x0, y1, z), (x0, y0, z), (xc, y0, z + h), (xc, y1, z + h)], [(0, 1, 2, 3)], mt)
        for y in (y0 + beiral, y1 - beiral):
            m.add([(x0 + beiral, y, z), (x1 - beiral, y, z), (xc, y, z + h)], [(0, 1, 2), (2, 1, 0)], m_oitao or mt)
    m.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [(3, 2, 1, 0)], M("madeira"))

def escada_reta(m, x, y, dirv, largura, z_base, n, mt, m_lado=None, mureta=True, prof=0.0):
    """n degraus (espelho 0,1875 / piso 0,27) subindo no sentido dirv a partir da linha (x,y). Retorna o ponto do topo."""
    d = Vector(dirv).normalized(); t = Vector((-d.y, d.x)); o = V(x, y)
    for k in range(n):
        p0 = o + d * (PISO * k); p1 = o + d * max(PISO * n + 0.3, prof)
        zt = z_base + ESPELHO * (k + 1)
        pts = [p0 - t * largura / 2, p0 + t * largura / 2, p1 + t * largura / 2, p1 - t * largura / 2]
        m.prisma(pts, z_base - 0.02, zt, mt)
    if mureta:
        for sg in (-1, 1):
            q0 = o + t * sg * (largura / 2 + 0.15); q1 = q0 + d * max(PISO * n + 0.3, prof)
            pts = [q0 - t * 0.15, q0 + t * 0.15, q1 + t * 0.15, q1 - t * 0.15]
            m.prisma(pts, z_base - 0.02, z_base + ESPELHO * n + 0.3, m_lado or M("pedra"))
    return o + d * (PISO * n)

def janela_quad(m, eixo, pos, s, zb, sgn):
    """janela cenográfica 1,2 × 1,15 (02_correcoes) colada na fachada, peitoril em zb."""
    if eixo == 'x':
        caixa_xy(m, s - 0.6, s + 0.6, pos + sgn * 0.01, pos + sgn * 0.05, zb, zb + 1.15, M("vidro"))
        caixa_xy(m, s - 0.7, s + 0.7, pos + sgn * 0.0, pos + sgn * 0.10, zb - 0.07, zb, M("laje"))
    else:
        caixa_xy(m, pos + sgn * 0.01, pos + sgn * 0.05, s - 0.6, s + 0.6, zb, zb + 1.15, M("vidro"))
        caixa_xy(m, pos + sgn * 0.0, pos + sgn * 0.10, s - 0.7, s + 0.7, zb - 0.07, zb, M("laje"))

def porta_quad(m, eixo, pos, s, z0, sgn, mt=None, larg=1.21, alt=2.27):
    mt = mt or M("porta_madeira")
    if eixo == 'x': caixa_xy(m, s - larg / 2, s + larg / 2, pos + sgn * 0.01, pos + sgn * 0.06, z0, z0 + alt, mt)
    else: caixa_xy(m, pos + sgn * 0.01, pos + sgn * 0.06, s - larg / 2, s + larg / 2, z0, z0 + alt, mt)

# ------------------------------------------------------------------ biblioteca (assets do 02_correcoes + feitos aqui)
def etapa_biblioteca():
    lib = colecao("Biblioteca_assets")
    quer = {"LIB_Arvore_A": "Tree_01_A_LOD1", "LIB_Arvore_B": "Tree_02_B_LOD1", "LIB_Arvore_Willow": "Tree_Willow_B_LOD1",
            "LIB_Arbusto_A": "Bush_01_LOD1", "LIB_Poste_rua": "Poste_01", "LIB_Poste_rua_caixa": "Poste_44.001",
            "LIB_Porta_sacada": "Modelo_porta_sacada"}
    faltam = {k: v for k, v in quer.items() if not bpy.data.objects.get(k)}
    if faltam:
        with bpy.data.libraries.load(L.REF, link=False) as (src, dst):
            sb = [n for n in src.objects if n.startswith("SM_FoliageBush")][:1]
            dst.objects = [n for n in faltam.values() if n in src.objects] + sb
        if sb: faltam["LIB_Arbusto_B"] = sb[0]
        bpy.context.view_layer.update()
        for novo, n in faltam.items():
            o = bpy.data.objects.get(n)
            if o is None: print("FALTA no 02_correcoes:", n); continue
            me = o.data.copy(); me.name = novo; me.transform(o.matrix_world)
            vs = [v.co for v in me.vertices]
            mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
            c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
            if novo.startswith("LIB_Poste"):
                t = o.matrix_world.translation; c = Vector((t.x, t.y, mn.z))
            me.transform(Matrix.Translation(-c))
            ob = bpy.data.objects.new(novo, me); lib.objects.link(ob)
            LIB_H[novo] = mx.z - mn.z
            print(novo, "dim", tuple(round(mx[i] - mn[i], 2) for i in range(3)), "faces", len(me.polygons))
        for o in list(bpy.data.objects):
            if not o.name.startswith("LIB_") and not o.users_collection: bpy.data.objects.remove(o)
        for n in faltam.values():
            o = bpy.data.objects.get(n)
            if o and not o.name.startswith("LIB_"): bpy.data.objects.remove(o)
    lib_arvores_jogo(lib)
    L.lib_palmeiras()
    # banco de praça (assento a 0,48 m = altura dos NPCs sentados), frente para +Y
    if not bpy.data.objects.get("LIB_Banco"):
        m = Malha()
        for u in (-0.75, 0.75):
            m.caixa(u, 0.0, 0.0, 0.10, 0.42, ASSENTO - 0.05, M("concreto_escuro"))
            m.caixa(u, -0.22, ASSENTO - 0.05, 0.08, 0.06, 0.45, M("metal"))
        for v in (-0.15, 0.0, 0.15):
            m.caixa(0, v, ASSENTO - 0.04, 1.8, 0.13, 0.04, M("madeira2"))
        for zz in (ASSENTO + 0.12, ASSENTO + 0.30):
            m.caixa(0, -0.23, zz, 1.8, 0.04, 0.12, M("madeira2"))
        m.objeto("LIB_Banco", lib); LIB_H["LIB_Banco"] = ASSENTO + 0.42
    if not bpy.data.objects.get("LIB_Lixeira"):
        m = Malha(); m.cilindro(0, 0, 0, 0.05, 0.6, M("metal"), n=6)
        m.cilindro(0, 0, 0.35, 0.24, 0.62, M("lixeira"), n=14); m.cilindro(0, 0, 0.97, 0.26, 0.05, M("metal"), n=14)
        m.objeto("LIB_Lixeira", lib); LIB_H["LIB_Lixeira"] = 1.02
    if not bpy.data.objects.get("LIB_Poste_globo"):
        m = Malha(); m.cilindro(0, 0, 0, 0.18, 0.5, M("metal"), n=10, r1=0.11)
        m.cilindro(0, 0, 0.5, 0.06, 3.5, M("metal"), n=8, r1=0.045)
        m.cilindro(0, 0, 3.95, 0.09, 0.12, M("metal"), n=8)
        m.esfera((0, 0, 4.3), 0.27, M("lampada"), sub=2)
        m.objeto("LIB_Poste_globo", lib); LIB_H["LIB_Poste_globo"] = 4.57
    for k in range(3):
        n = f"LIB_Flores_{k + 1}"
        if bpy.data.objects.get(n): continue
        r = random.Random(50 + k); m = Malha(); fl = ["flor_rosa", "flor_verm", "flor_amar"][k]
        for j in range(3):
            a = r.uniform(0, 6.28); d = r.uniform(0, 0.4); rr = r.uniform(0.35, 0.5)
            m.esfera((math.cos(a) * d, math.sin(a) * d, rr * 0.6), rr, M("arbusto"), sub=1, esc=(1, 1, 0.7))
        for j in range(9):
            a = r.uniform(0, 6.28); d = r.uniform(0, 0.6)
            m.esfera((math.cos(a) * d, math.sin(a) * d, 0.55 + r.uniform(0, 0.2)), 0.09, M(fl), sub=0)
        m.objeto(n, lib); LIB_H[n] = 0.8
    for lc in bpy.context.view_layer.layer_collection.children:
        if lc.collection == lib: lc.exclude = True
    bpy.context.view_layer.update()
    for o in lib.objects:
        if o.type == 'MESH': LIB_H[o.name] = o.dimensions.z      # altura real de cada modelo (escala 1)
    json.dump(LIB_H, open(os.path.join(L.GER, "lib_alturas.json"), "w"))
    print("biblioteca:", sorted(o.name for o in lib.objects))

def lib_arvores_jogo(lib):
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

def carregar_alturas():
    p = os.path.join(L.GER, "lib_alturas.json")
    if os.path.exists(p): LIB_H.update(json.load(open(p)))

# ------------------------------------------------------------------ chão, ruas, calçadas
def bloco_calcada(m, x0, x1, y0, y1, r, mt_topo, furos=()):
    pts = rect_arred(x0, x1, y0, y1, r, 6)
    if furos:
        n0 = len(m.f)
        m.prisma(pts, Z_ASF - 0.05, Z_CALC, M("meiofio"), tampa_baixo=False)
        m.f.pop(n0); m.fm.pop(n0)            # tira a tampa de cima do prisma e refaz com furo
        face_com_furos(m, anti_horario(pts), list(furos), Z_CALC, mt_topo)
    else:
        m.prisma(pts, Z_ASF - 0.05, Z_CALC, M("meiofio"), m_topo=mt_topo, tampa_baixo=False)

def etapa_chao():
    col = col_raiz("Chao_e_ruas")
    # asfalto contínuo por baixo de tudo (só aparece onde não há calçada/praça)
    m = Malha(); face_com_furos(m, [V(-LIMX, -LIMY), V(LIMX, -LIMY), V(LIMX, LIMY), V(-LIMX, LIMY)], [loop_bowl()], Z_ASF, M("asfalto"))
    m.objeto("Asfalto_ruas", col)
    # quarteirão da praça (piso intertravado; o resto da praça fica por cima)
    m = Malha(); bloco_calcada(m, PX0, PX1, PY0, PY1, 4.0, M("piso"), furos=[loop_bowl()]); m.objeto("Praca_piso", col)
    # guia pintada (amarelo/grafite a cada 1 m) no topo do meio-fio da praça
    m = Malha(); contorno = rect_arred(PX0, PX1, PY0, PY1, 4.0, 6); dentro_ = offset_poly(anti_horario(contorno), -0.18)
    contorno = anti_horario(contorno)
    for i in range(len(contorno)):
        a0, a1 = contorno[i], contorno[(i + 1) % len(contorno)]; b0, b1 = dentro_[i], dentro_[(i + 1) % len(dentro_)]
        L_ = (a1 - a0).length; n = max(1, int(round(L_ / 1.0)))
        for k in range(n):
            t0, t1 = k / n, (k + 1) / n
            q = [a0.lerp(a1, t0), a0.lerp(a1, t1), b0.lerp(b1, t1), b0.lerp(b0 if False else b1, t0)]
            q[3] = b0.lerp(b1, t0)
            mt = M("guia_amarela") if (k + i) % 2 == 0 else M("guia_escura")
            m.add([(p.x, p.y, Z_CALC + 0.004) for p in q], [(0, 1, 2, 3)], mt)
    m.objeto("Praca_guia_pintada", col)
    # quarteirões vizinhos (calçada 3 m + lotes das casas)
    blocos = []
    ext_x = [(-LIMX - 5, XW - RUA / 2), (XE + RUA / 2, LIMX + 5)]
    ext_y = [(-LIMY - 5, YS - RUA / 2), (YN + RUA / 2, LIMY + 5)]
    for xa, xb in ext_x:
        for ya, yb in ext_y: blocos.append((xa, xb, ya, yb))                      # cantos
    tn, ts = TRANSV["N"], TRANSV["S"]; tw, te = TRANSV["W"], TRANSV["E"]
    blocos += [(PX0, tn - RUA / 2, YN + RUA / 2, LIMY + 5), (tn + RUA / 2, PX1, YN + RUA / 2, LIMY + 5),
               (PX0, ts - RUA / 2, -LIMY - 5, YS - RUA / 2), (ts + RUA / 2, PX1, -LIMY - 5, YS - RUA / 2),
               (-LIMX - 5, XW - RUA / 2, PY0, tw - RUA / 2), (-LIMX - 5, XW - RUA / 2, tw + RUA / 2, PY1),
               (XE + RUA / 2, LIMX + 5, PY0, te - RUA / 2), (XE + RUA / 2, LIMX + 5, te + RUA / 2, PY1)]
    for i, (xa, xb, ya, yb) in enumerate(blocos):
        m = Malha(); bloco_calcada(m, xa, xb, ya, yb, 3.0, M("calcada")); m.objeto(f"Quarteirao_{i + 1:02d}", col)
    # sinalização: eixo tracejado e faixas de pedestre
    ruas = [("x", YN, -LIMX, LIMX), ("x", YS, -LIMX, LIMX), ("y", XW, -LIMY, LIMY), ("y", XE, -LIMY, LIMY),
            ("y", tn, YN, LIMY), ("y", ts, -LIMY, YS), ("x", tw, -LIMX, XW), ("x", te, XE, LIMX)]
    cruz = [(XW, YN), (XE, YN), (XW, YS), (XE, YS), (tn, YN), (ts, YS), (XW, tw), (XE, te)]
    m = Malha()
    for eixo, c, a, b in ruas:
        s = a + 2
        while s < b - 3:
            perto = any((abs(s - (cx if eixo == "x" else cy)) < RUA / 2 + 7) and abs(c - (cy if eixo == "x" else cx)) < 1 for cx, cy in cruz)
            if not perto:
                if eixo == "x": caixa_xy(m, s, s + 3, c - 0.06, c + 0.06, Z_ASF, Z_ASF + 0.004, M("faixa"))
                else: caixa_xy(m, c - 0.06, c + 0.06, s, s + 3, Z_ASF, Z_ASF + 0.004, M("faixa"))
            s += 6
    def zebra(eixo_rua, c_rua, s):
        """faixa de pedestre atravessando a rua (eixo_rua = sentido do tráfego) no ponto s ao longo dela."""
        k = -RUA / 2 + 0.5
        while k < RUA / 2 - 0.5:
            if eixo_rua == "x": caixa_xy(m, s - 1.5, s + 1.5, c_rua + k, c_rua + k + 0.4, Z_ASF, Z_ASF + 0.005, M("faixa"))
            else: caixa_xy(m, c_rua + k, c_rua + k + 0.4, s - 1.5, s + 1.5, Z_ASF, Z_ASF + 0.005, M("faixa"))
            k += 0.8
    d = RUA / 2 + 3.0
    for cx, cy in [(XW, YN), (XE, YN), (XW, YS), (XE, YS)]:
        for sg in (-1, 1):
            zebra("x", cy, cx + sg * d); zebra("y", cx, cy + sg * d)
    zebra("x", YN, tn - d); zebra("x", YN, tn + d); zebra("y", tn, YN + d)
    zebra("x", YS, ts - d); zebra("x", YS, ts + d); zebra("y", ts, YS - d)
    zebra("y", XW, tw - d); zebra("y", XW, tw + d); zebra("x", tw, XW - d)
    zebra("y", XE, te - d); zebra("y", XE, te + d); zebra("x", te, XE + d)
    m.objeto("Sinalizacao_horizontal", col)
    print("chão ok", len(blocos), "quarteirões")

# ------------------------------------------------------------------ campão (platô de 2 degraus com talude gramado)
def etapa_campao():
    col = col_raiz("Campao")
    Cp = campao_poly(); Ci = offset_poly(Cp, -1.4)
    m = Malha()
    ngon_tri(m, Ci, Z_CAMPO, M("campao"))
    k = len(Cp)
    for i in range(k):
        j = (i + 1) % k
        m.add([(Cp[i].x, Cp[i].y, Z_CALC - 0.03), (Cp[j].x, Cp[j].y, Z_CALC - 0.03), (Ci[j].x, Ci[j].y, Z_CAMPO), (Ci[i].x, Ci[i].y, Z_CAMPO)], [(0, 1, 2, 3)], M("campao"))
    m.objeto("Campao_grama_terra", col)
    # passeio de concreto em volta (3,5 m), 2 cm acima do intertravado
    Co = offset_poly(Cp, 3.5); m = Malha()
    for i in range(k):
        j = (i + 1) % k
        m.add([(Cp[i].x, Cp[i].y, Z_CALC + 0.02), (Co[i].x, Co[i].y, Z_CALC + 0.02), (Co[j].x, Co[j].y, Z_CALC + 0.02), (Cp[j].x, Cp[j].y, Z_CALC + 0.02)], [(0, 1, 2, 3)], M("passeio"))
        m.add([(Co[i].x, Co[i].y, Z_CALC - 0.02), (Co[j].x, Co[j].y, Z_CALC - 0.02), (Co[j].x, Co[j].y, Z_CALC + 0.02), (Co[i].x, Co[i].y, Z_CALC + 0.02)], [(0, 1, 2, 3)], M("concreto_escuro"))
    m.objeto("Passeio_do_campao", col)
    # escadarias: acesso principal (sul, eixo da rua sul) e norte (frente do Hall); 2 degraus de 0,1875 / 0,27
    pos_esc = []
    for nome, (x, ysentido) in {"Escadaria_Sul": (-9.0, -1), "Escadaria_Norte": (-1.0, 1)}.items():
        # ponto da borda do campão nessa vertical
        ys = [((Cp[i].y + Cp[(i + 1) % k].y) / 2) for i in range(k) if (Cp[i].x - x) * (Cp[(i + 1) % k].x - x) <= 0]
        yb = min(ys) if ysentido < 0 else max(ys)
        m = Malha(); escada_reta(m, x, yb + ysentido * 0.3, (0, -ysentido), 8.0, Z_CALC, 2, M("pedra"), m_lado=M("pedra_escura"), prof=1.85)
        m.objeto(nome, col, pivo=(x, yb, Z_CALC)); pos_esc.append((x, round(yb, 2)))
    json.dump(pos_esc, open(os.path.join(L.GER, "escadarias.json"), "w"))
    print("campão ok: área %.0f m²" % area(Cp), "| platô a %.3f m" % Z_CAMPO)

# ------------------------------------------------------------------ canteiros (mureta 0,30 m) + vegetação
def poligonos_canteiros():
    out = []
    praca_in = [V(PX0 + 0.6, PY0 + 0.6), V(PX1 - 0.6, PY0 + 0.6), V(PX1 - 0.6, PY1 - 0.6), V(PX0 + 0.6, PY1 - 0.6)]
    redonda = V(-104.0, -66.0)
    for c in P["canteiros"]:
        pts = anti_horario([V(x, y) for x, y in c])
        pts = [V(min(max(p.x, PX0 + 0.6), PX1 - 0.6), min(max(p.y, PY0 + 0.6), PY1 - 0.6)) for p in pts]
        cen = sum(pts, Vector((0, 0))) / len(pts)
        if (cen - redonda).length < 5: continue
        pts = simplificar(pts, 0.55)
        if len(pts) < 3: continue
        pts = chaikin(anti_horario(pts), 3)
        # remove pontos quase repetidos
        lim = [pts[0]]
        for p in pts[1:]:
            if (p - lim[-1]).length > 0.35: lim.append(p)
        if len(lim) >= 3 and abs(area(lim)) > 6: out.append(anti_horario(lim))
    return out

def etapa_canteiros():
    col = col_raiz("Canteiros")
    polys = poligonos_canteiros()
    sem_borda = 0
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
        else: ngon_tri(m, pts, Z_CALC + 0.30, M("grama")); sem_borda += 1
        cen = sum(pts, Vector((0, 0))) / k
        m.objeto(f"Canteiro_{n + 1:03d}", col, pivo=(cen.x, cen.y, Z_CALC))
    json.dump([[(round(p.x, 2), round(p.y, 2)) for p in q] for q in polys], open(os.path.join(L.GER, "canteiros_finais.json"), "w"))
    print("canteiros:", len(polys), "| sem borda interna (contorno estreito):", sem_borda)

TONS = ["", "_claro", "_escuro"]

def arvore_copa(nome, p, col, copa, parent=None):
    """árvore de copa densa do jogo (arvore_media/media2/grande do 02_correcoes); escala pela copa medida na vista de cima."""
    base = "LIB_Arvore_grande" if copa >= 10.5 else rng.choice(["LIB_Arvore_media", "LIB_Arvore_media2"])
    lib = base + rng.choice(TONS)
    larg = max(bpy.data.objects[base].dimensions.x, bpy.data.objects[base].dimensions.y)
    esc = min(2.6, max(1.15, copa / larg))
    ob = inst(nome, lib, p, col, parent=parent); ob.scale = (esc,) * 3
    return ob

PALMEIRAS_PX = [(650, 765), (800, 775), (697, 207), (640, 192), (215, 95), (240, 330), (232, 527), (1160, 245), (1300, 452), (1290, 597),
                (1298, 716), (222, 655), (582, 770), (868, 770), (600, 140), (1360, 640)]

def etapa_vegetacao():
    carregar_alturas()
    col = col_raiz("Vegetacao")
    cant = [anti_horario([V(x, y) for x, y in q]) for q in json.load(open(os.path.join(L.GER, "canteiros_finais.json")))]
    Cp = campao_poly(); Co = offset_poly(Cp, 3.6)
    S = P["escala_m_por_px"]; OX, OY = P["origem_px"]
    palm = [V((x - OX) * S, (OY - y) * S) for x, y in PALMEIRAS_PX]
    bloq = [(c["x0"] - 1, c["x1"] + 1, c["y0"] - 1, c["y1"] + 1) for k, c in C.items()]
    bloq.append((-104 - 11.5, -104 + 11.5, -66 - 11.5, -66 + 11.5))     # praça redonda (árvore própria no meio)
    n_arv = 0; postos = []
    def livre(p, r=2.5): return all((p - q).length > r for q in postos)
    for t in P["arvores_densas"]:
        p = V(t["x"], t["y"])
        if dentro(p, Co): continue
        if any(x0 <= p.x <= x1 and y0 <= p.y <= y1 for x0, x1, y0, y1 in bloq): continue
        alvo = None
        for q in cant:
            if dentro(p, q): alvo = q; break
        if alvo is None:
            best = None
            for q in cant:
                d = dist_poly(p, q)
                if d < 3.0 and (best is None or d < best[0]): best = (d, q)
            if best:
                q = best[1]; cen = sum(q, Vector((0, 0))) / len(q)
                for f in (0.2, 0.4, 0.6, 0.8):
                    pp = p.lerp(cen, f)
                    if dentro(pp, q) and dist_poly(pp, q) > 0.8: p = pp; alvo = q; break
        if alvo is None:
            # na beira do quarteirão: árvore de calçada (caldeira) só se estiver a < 3 m do meio-fio
            if min(p.x - PX0, PX1 - p.x, p.y - PY0, PY1 - p.y) > 3.0: continue
        if not livre(p, max(2.0, t["copa"] * 0.3)): continue
        postos.append(p)
        z = Z_CALC + 0.24 if alvo else Z_CALC
        e_palm = any((p - q).length < 5 for q in palm)
        d = t["copa"]
        if e_palm:
            ob = palmeira(f"Palmeira_{n_arv + 1:03d}", p, col, h=rng.uniform(7.0, 9.5))
        else:
            ob = arvore_copa(f"Arvore_{n_arv + 1:03d}", p, col, d)
        ob.location.z = z; n_arv += 1
    # arbustos e flores na borda interna dos canteiros (a cada ~2,6 m, 0,9 m para dentro)
    n_arb = 0
    for qi, q in enumerate(cant):
        inn = offset_poly(q, -0.9); per = sum((inn[(i + 1) % len(inn)] - inn[i]).length for i in range(len(inn)))
        if per < 4: continue
        passo = 2.6; s = rng.uniform(0, passo); acum = 0.0
        for i in range(len(inn)):
            a, b = inn[i], inn[(i + 1) % len(inn)]; Lg = (b - a).length
            while s < acum + Lg:
                p = a.lerp(b, (s - acum) / max(Lg, 1e-6))
                if dentro(p, q) and all((p - t).length > 1.6 for t in postos):
                    lib = rng.choice(["LIB_Arbusto_A", "LIB_Arbusto_B", "LIB_Flores_1", "LIB_Flores_2", "LIB_Flores_3", "LIB_Arbusto_A"])
                    h = rng.uniform(1.0, 1.5) if lib.startswith("LIB_Arbusto") else rng.uniform(0.7, 0.95)
                    ob = inst(f"Arbusto_{n_arb + 1:04d}", lib, p, col, h=h); ob.location.z = Z_CALC + 0.24; n_arb += 1
                s += passo * rng.uniform(0.8, 1.25)
            acum += Lg
    print("vegetação: árvores", n_arv, "arbustos/flores", n_arb)

# ------------------------------------------------------------------ Hall da Fama (borda norte)
def etapa_hall():
    col = col_raiz("Hall_da_Fama")
    zf = Z_CALC + ESPELHO                       # piso interno: 1 degrau acima do passeio
    e = empty("Hall_da_Fama", (-1.0, 72.0, Z_CALC), col)
    X0, X1, Y0, Y1 = -15.0, 13.0, 64.0, 83.4      # corpo principal (laranja, 2 pavimentos)
    BX0, BX1, BY0 = -6.5, 4.5, 61.5               # bloco central branco (vestíbulo) avançando para o campo
    WX0, WY0, WY1 = -25.0, 66.0, 80.0             # ala oeste (1 pavimento, telhado cerâmico)
    H1, H2, PLAT = 4.2, 3.6, 0.9
    esp = 0.25
    m = Malha()
    # piso, laje do 1º pavimento e laje de cobertura
    caixa_xy(m, X0, X1, Y0, Y1, Z_CALC - 0.02, zf, M("concreto"))
    caixa_xy(m, BX0, BX1, BY0, Y0, Z_CALC - 0.02, zf, M("concreto"))
    caixa_xy(m, WX0, X0, WY0, WY1, Z_CALC - 0.02, zf, M("concreto"))
    caixa_xy(m, X0 + esp / 2, X1 - esp / 2, Y0 + esp / 2, Y1 - esp / 2, zf, zf + 0.01, M("piso_interno"))
    caixa_xy(m, BX0 + esp / 2, BX1 - esp / 2, BY0 + esp / 2, Y0 + esp / 2, zf, zf + 0.01, M("piso_interno"))
    caixa_xy(m, WX0 + esp / 2, X0 - esp / 2, WY0 + esp / 2, WY1 - esp / 2, zf, zf + 0.01, M("piso_interno"))
    zt1 = zf + H1
    caixa_xy(m, X0, X1, Y0, Y1, zt1, zt1 + 0.25, M("laje"))
    caixa_xy(m, BX0, BX1, BY0, Y0, zt1, zt1 + 0.25, M("laje"))
    zt2 = zt1 + 0.25 + H2
    caixa_xy(m, X0, X1, Y0, Y1, zt2, zt2 + 0.25, M("laje"))
    # paredes do térreo (vãos reais: portas de vidro do vestíbulo, janelas, porta para a ala oeste)
    zp = zf + 2.10
    jan = lambda s: (s - 1.0, s + 1.0, zf + 1.0, zf + 2.6)
    parede(m, 'x', Y1 - esp / 2, X0, X1, zf, zt1, esp, [jan(s) for s in (-11, -6, -1, 4, 9)], M("hall_laranja"), M("interior"), ext_pos=True)
    parede(m, 'x', Y0 + esp / 2, X0, BX0, zf, zt1, esp, [jan(s) for s in (-12.2, -9.0)], M("hall_laranja"), M("interior"), ext_pos=False)
    parede(m, 'x', Y0 + esp / 2, BX1, X1, zf, zt1, esp, [jan(s) for s in (7.4, 10.4)], M("hall_laranja"), M("interior"), ext_pos=False)
    parede(m, 'y', X1 - esp / 2, Y0, Y1, zf, zt1, esp, [(s - 1.0, s + 1.0, zf + 1.0, zf + 2.6) for s in (68, 73.5, 79)], M("hall_laranja"), M("interior"), ext_pos=True)
    parede(m, 'y', X0 + esp / 2, Y0, Y1, zf, zt1, esp, [(72.4, 73.6, zf, zf + 2.27)], M("hall_laranja"), M("interior"), ext_pos=False)
    # vestíbulo: 3 portas de vidro duplas (2 × porta_sacada 1,04 × 2,10) + bandeira de vidro
    portas = [-4.0, -1.0, 2.0]
    parede(m, 'x', BY0 + esp / 2, BX0, BX1, zf, zt1, esp, [(s - 1.04, s + 1.04, zf, zf + 2.75) for s in portas], M("hall_branco"), M("interior"), ext_pos=False)
    for s in portas:
        caixa_xy(m, s - 1.04, s + 1.04, BY0 + 0.08, BY0 + 0.12, zp + 0.05, zf + 2.75, M("vidro"))
    parede(m, 'y', BX0 + esp / 2, BY0, Y0, zf, zt1, esp, [], M("hall_branco"), M("interior"), ext_pos=False)
    parede(m, 'y', BX1 - esp / 2, BY0, Y0, zf, zt1, esp, [], M("hall_branco"), M("interior"), ext_pos=True)
    # 2º pavimento (cenográfico, fechado) com janelas aplicadas
    caixa_xy(m, X0, X1, Y0, Y1, zt1 + 0.25, zt2, M("hall_creme"))
    for s in (-12, -8.5, 6.0, 9.5):
        janela_quad(m, 'x', Y0, s, zt1 + 1.2, -1)
    for s in (-11, -6, -1, 4, 9):
        janela_quad(m, 'x', Y1, s, zt1 + 1.2, 1)
    for s in (68, 73.5, 79):
        janela_quad(m, 'y', X1, s, zt1 + 1.2, 1)
    # bloco central branco mais alto (fachada do Hall) + platibandas
    caixa_xy(m, BX0, BX1, BY0, Y0 + 3.0, zt1 + 0.25, zt2 + 2.2, M("hall_branco"))
    caixa_xy(m, BX0 - 0.15, BX1 + 0.15, BY0 - 0.15, Y0 + 3.15, zt2 + 2.2, zt2 + 2.45, M("laje"))
    parede(m, 'x', Y0 + 0.1, X0, X1, zt2 + 0.25, zt2 + 0.25 + PLAT, 0.2, [], M("hall_creme"), M("hall_creme"))
    parede(m, 'x', Y1 - 0.1, X0, X1, zt2 + 0.25, zt2 + 0.25 + PLAT, 0.2, [], M("hall_creme"), M("hall_creme"))
    parede(m, 'y', X0 + 0.1, Y0, Y1, zt2 + 0.25, zt2 + 0.25 + PLAT, 0.2, [], M("hall_creme"), M("hall_creme"))
    parede(m, 'y', X1 - 0.1, Y0, Y1, zt2 + 0.25, zt2 + 0.25 + PLAT, 0.2, [], M("hall_creme"), M("hall_creme"))
    # marquise do vestíbulo sobre 4 colunas + degrau e rampa 1:12 de acesso
    caixa_xy(m, BX0 - 0.6, BX1 + 0.6, BY0 - 3.2, BY0, zt1 - 0.35, zt1 - 0.1, M("hall_branco"))
    for s in (BX0 - 0.3, -2.5, 0.5, BX1 + 0.3):
        m.cilindro(s, BY0 - 2.9, zf, 0.18, zt1 - 0.35 - zf, M("hall_branco"), n=12)
    caixa_xy(m, BX0 - 0.6, BX1 + 0.6, BY0 - 3.2, BY0, Z_CALC - 0.02, zf, M("pedra"))    # patamar da marquise (no nível do piso)
    # a frente do patamar é o degrau único (espelho 0,1875); rampa 1:12 no lado leste
    rl = ESPELHO * 12
    m.add([(BX1 - 1.0, BY0 - 3.2 - rl, Z_CALC), (BX1 + 0.6, BY0 - 3.2 - rl, Z_CALC), (BX1 + 0.6, BY0 - 3.2, zf), (BX1 - 1.0, BY0 - 3.2, zf)], [(0, 1, 2, 3)], M("concreto"))
    m.add([(BX1 - 1.0, BY0 - 3.2 - rl, Z_CALC), (BX1 - 1.0, BY0 - 3.2, zf), (BX1 - 1.0, BY0 - 3.2, Z_CALC)], [(0, 1, 2)], M("concreto"))
    m.add([(BX1 + 0.6, BY0 - 3.2 - rl, Z_CALC), (BX1 + 0.6, BY0 - 3.2, Z_CALC), (BX1 + 0.6, BY0 - 3.2, zf)], [(0, 1, 2)], M("concreto"))
    m.objeto("Hall_corpo", col, pivo=(-1.0, 72.0, Z_CALC), parent=e)
    # ala oeste (sala de troféus/arquivo) com telhado cerâmico
    m = Malha(); hw = 4.0
    parede(m, 'x', WY1 - esp / 2, WX0, X0, zf, zf + hw, esp, [(-22.5, -20.5, zf + 1.0, zf + 2.15), (-19, -17, zf + 1.0, zf + 2.15)], M("hall_laranja"), M("interior"))
    parede(m, 'x', WY0 + esp / 2, WX0, X0, zf, zf + hw, esp, [(-22.5, -20.5, zf + 1.0, zf + 2.15), (-19, -17, zf + 1.0, zf + 2.15)], M("hall_laranja"), M("interior"), ext_pos=False)
    parede(m, 'y', WX0 + esp / 2, WY0, WY1, zf, zf + hw, esp, [(71.5, 74.5, zf + 1.0, zf + 2.15)], M("hall_laranja"), M("interior"), ext_pos=False)
    caixa_xy(m, WX0, X0, WY0, WY1, zf + hw, zf + hw + 0.12, M("laje"))
    telhado_4aguas(m, WX0, X0, WY0, WY1, zf + hw + 0.12, 0.6, 0.55, M("telha"))
    m.objeto("Hall_ala_oeste", col, pivo=(-20.0, 73.0, Z_CALC), parent=e)
    # portas de vidro (modelo do 02_correcoes) nos 3 vãos do vestíbulo
    lib = bpy.data.objects.get("LIB_Porta_sacada")
    if lib:
        for i, s in enumerate(portas):
            for k, dx in enumerate((-0.52, 0.52)):
                ob = bpy.data.objects.new(f"Hall_porta_vidro_{i + 1}{'ab'[k]}", lib.data)
                ob.location = (s + dx, BY0 + 0.10, zf); ob.rotation_euler = (0, 0, 0)
                col.objects.link(ob); ob.parent = e; ob.matrix_parent_inverse = Matrix.Translation(e.location).inverted()
    # reservas do interior (marcadores para a etapa de interiores)
    for nome, p in {"Reserva_mural_historia": (-1.0, 83.0), "Reserva_pipas_parede_leste": (12.6, 73.5), "Reserva_fotos_parede_oeste": (-14.6, 76.0),
                    "Reserva_trofeus_ala_oeste": (-20.0, 79.5), "Reserva_lugar_do_campeao": (-1.0, 74.0), "Reserva_balcao_recepcao": (-1.0, 63.0)}.items():
        r = empty(nome, (p[0], p[1], zf), col, parent=e); r.empty_display_type = 'CUBE'; r.empty_display_size = 0.5
    print("hall ok")

# ------------------------------------------------------------------ pavilhão de inscrição (perto do Hall)
def etapa_pavilhao():
    col = col_raiz("Pavilhao_inscricao")
    cx, cy = 19.5, 53.5; w, d, h = 10.0, 7.0, 3.1
    e = empty("Pavilhao_inscricao", (cx, cy, Z_CALC), col)
    m = Malha()
    caixa_xy(m, cx - w / 2 - 0.5, cx + w / 2 + 0.5, cy - d / 2 - 0.5, cy + d / 2 + 0.5, Z_CALC - 0.02, Z_CALC + 0.04, M("concreto"))
    for sx in (-w / 2, 0, w / 2):
        for sy in (-d / 2, d / 2):
            caixa_xy(m, cx + sx - 0.12, cx + sx + 0.12, cy + sy - 0.12, cy + sy + 0.12, Z_CALC, Z_CALC + h, M("madeira"))
    for sy in (-d / 2, d / 2):
        caixa_xy(m, cx - w / 2 - 0.4, cx + w / 2 + 0.4, cy + sy - 0.1, cy + sy + 0.1, Z_CALC + h, Z_CALC + h + 0.3, M("madeira"))
    k = -w / 2
    while k <= w / 2 + 0.01:
        caixa_xy(m, cx + k - 0.05, cx + k + 0.05, cy - d / 2 - 0.4, cy + d / 2 + 0.4, Z_CALC + h + 0.3, Z_CALC + h + 0.45, M("madeira2")); k += 0.6
    m.add([(cx - w / 2 - 0.5, cy - d / 2 - 0.6, Z_CALC + h + 0.47), (cx + w / 2 + 0.5, cy - d / 2 - 0.6, Z_CALC + h + 0.47),
           (cx + w / 2 + 0.5, cy + d / 2 + 0.6, Z_CALC + h + 0.62), (cx - w / 2 - 0.5, cy + d / 2 + 0.6, Z_CALC + h + 0.62)], [(0, 1, 2, 3), (3, 2, 1, 0)], M("policarbonato"))
    # balcão de inscrição (1,05 m) e painel do chaveamento voltado para o campo (sul)
    caixa_xy(m, cx - 2.5, cx + 1.0, cy + 0.6, cy + 1.2, Z_CALC, Z_CALC + 1.05, M("madeira2"))
    caixa_xy(m, cx - 2.6, cx + 1.1, cy + 0.55, cy + 1.25, Z_CALC + 1.05, Z_CALC + 1.10, M("madeira"))
    caixa_xy(m, cx + 1.8, cx + 4.6, cy + d / 2 - 0.35, cy + d / 2 - 0.2, Z_CALC + 0.4, Z_CALC + 2.6, M("mural"))
    m.objeto("Pavilhao_estrutura", col, pivo=(cx, cy, Z_CALC), parent=e)
    r = empty("Reserva_mural_chaveamento", (cx + 3.2, cy + d / 2 - 0.4, Z_CALC + 1.5), col, parent=e); r.empty_display_type = 'CUBE'; r.empty_display_size = 0.4
    print("pavilhão ok")

# ------------------------------------------------------------------ pista de skate (canto superior esquerdo)
def aplicar_bool(ob, cortador, op='DIFFERENCE'):
    md = ob.modifiers.new("bool", 'BOOLEAN'); md.operation = op; md.object = cortador; md.solver = 'EXACT'
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier=md.name)

def etapa_skate():
    col = col_raiz("Pista_skate")
    zd = Z_CALC + 0.02
    cx, cy = -105.5, 55.0
    e = empty("Pista_skate", (cx, cy, Z_CALC), col)
    contorno = rect_arred(-129.0, -82.0, 33.0, 77.5, 3.0, 6)
    # deck de concreto com o buraco do bowl
    m = Malha(); m.prisma(contorno, Z_CALC - 0.05, zd, M("skate"), tampa_baixo=False)
    m.f.pop(0); m.fm.pop(0)
    face_com_furos(m, anti_horario(contorno), [loop_bowl()], zd, M("skate"))
    m.objeto("Skate_deck", col, pivo=(cx, cy, Z_CALC), parent=e)
    BX, BY, R, ESX = BOWL
    # bowl: perfil de revolução (fundo plano + transição r 2,0 + 0,10 vertical)
    Rt, vert = 2.0, 0.10; zb = zd - Rt - vert
    prof = [(0.0, zb)] + [(R - Rt + Rt * math.sin(t), zb + Rt - Rt * math.cos(t)) for t in [i / 10 * math.pi / 2 for i in range(11)]] + [(R, zd)]
    m = Malha(); n = 48; mi = m.mi(M("skate")); b = len(m.v)
    for i in range(n):
        a = 2 * math.pi * i / n
        for r_, z_ in prof:
            m.v.append(Vector((BX + r_ * math.cos(a) * ESX, BY + r_ * math.sin(a), z_)))
    k = len(prof)
    for i in range(n):
        j = (i + 1) % n
        for s in range(k - 1):
            m.f.append((b + j * k + s, b + i * k + s, b + i * k + s + 1, b + j * k + s + 1)); m.fm.append(mi)
    # coping (tubo metálico na borda)
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n
        p0 = Vector((BX + R * math.cos(a0) * ESX, BY + R * math.sin(a0), zd)); p1 = Vector((BX + R * math.cos(a1) * ESX, BY + R * math.sin(a1), zd))
        mm = (p0 + p1) / 2; L_ = (p1 - p0).length; ang = math.atan2(p1.y - p0.y, p1.x - p0.x)
        m.caixa(mm.x, mm.y, zd - 0.03, L_ + 0.02, 0.07, 0.06, M("metal_cinza"), rot=ang)
    m.objeto("Skate_bowl", col, pivo=(BX, BY, zd), parent=e)
    # quarter pipes (raio 2,4 m, altura 1,6 m, deck 1,5 m, coping)
    def quarter(nome, x0, y0, comp, dirv, R=2.4, H=1.6, deckw=1.5):
        d = Vector(dirv).normalized(); t = Vector((-d.y, d.x)); o = V(x0, y0)
        tmax = math.acos((R - H) / R)
        perfil = [(R * math.sin(tmax * i / 10), zd + R * (1 - math.cos(tmax * i / 10))) for i in range(11)]
        u_top = perfil[-1][0]; perfil += [(u_top + deckw, zd + H), (u_top + deckw, zd)]
        m = Malha(); mi = m.mi(M("skate")); b = len(m.v); k = len(perfil)
        for side in (0, 1):
            for u, z in perfil:
                p = o - d * u + t * (comp * side)
                m.v.append(Vector((p.x, p.y, z)))
        for s in range(k - 1):
            m.f.append((b + s, b + s + 1, b + k + s + 1, b + k + s)); m.fm.append(mi)
        m.f.append(tuple(range(b, b + k))); m.fm.append(mi)
        m.f.append(tuple(range(b + k, b + 2 * k))[::-1]); m.fm.append(mi)
        # face de andar tem que olhar para +d e para cima (senão fica preta e some no Unity)
        f0 = m.f[0]; a_, b_, c_ = m.v[f0[0]], m.v[f0[1]], m.v[f0[2]]
        nrm = (b_ - a_).cross(c_ - a_)
        if nrm.dot(Vector((d.x, d.y, 0.5))) < 0:
            m.f = [tuple(reversed(fc)) for fc in m.f]
        pc = o - d * u_top
        m.caixa(*(pc + t * comp / 2), zd + H - 0.03, 0.07, abs(comp), 0.07, M("metal_cinza"), rot=math.atan2(d.y, d.x))
        m.objeto(nome, col, pivo=(x0, y0, zd), parent=e)
    quarter("Skate_quarter_leste", -85.9, 71.0, 28.0, (-1, 0))
    quarter("Skate_quarter_sul", -124.0, 36.9, -16.0, (0, 1))
    # funbox central com duas rampas, caixote (ledge) e corrimão sobre o funbox
    m = Malha(); fx, fy, fw, fd, fh, rp = -103.0, 50.0, 6.0, 4.0, 0.8, 2.4
    m.prisma([V(fx - fw / 2, fy - fd / 2), V(fx + fw / 2, fy - fd / 2), V(fx + fw / 2, fy + fd / 2), V(fx - fw / 2, fy + fd / 2)], zd, zd + fh, M("skate"))
    for sg in (-1, 1):
        x_a = fx + sg * fw / 2; x_b = x_a + sg * rp
        vv = [(x_a, fy - fd / 2, zd), (x_b, fy - fd / 2, zd), (x_a, fy - fd / 2, zd + fh), (x_a, fy + fd / 2, zd), (x_b, fy + fd / 2, zd), (x_a, fy + fd / 2, zd + fh)]
        fc = [(0, 1, 2), (5, 4, 3), (1, 4, 5, 2)] if sg > 0 else [(2, 1, 0), (3, 4, 5), (2, 5, 4, 1)]
        m.add(vv, fc, M("skate"))
    for sx in (-2.0, 2.0):
        m.caixa(fx + sx, fy, zd + fh, 0.06, 0.06, 0.35, M("metal"))
    m.caixa(fx, fy, zd + fh + 0.35, 4.4, 0.06, 0.05, M("metal_cinza"))
    m.objeto("Skate_funbox", col, pivo=(fx, fy, zd), parent=e)
    for nome, (x, y, comp, rot) in {"Skate_ledge_1": (-117.0, 43.0, 5.0, 0.0), "Skate_ledge_2": (-93.0, 66.0, 5.0, math.pi / 2)}.items():
        m = Malha(); m.caixa(x, y, zd, comp, 0.6, 0.45, M("concreto"), rot=rot); m.caixa(x, y, zd + 0.45, comp, 0.64, 0.03, M("metal_cinza"), rot=rot)
        m.objeto(nome, col, pivo=(x, y, zd), parent=e)
    m = Malha()
    for x in (-98.0, -92.0): m.caixa(x, 40.5, zd, 0.06, 0.06, 0.32, M("metal"))
    m.caixa(-95.0, 40.5, zd + 0.32, 6.4, 0.06, 0.05, M("metal_cinza"))
    m.objeto("Skate_corrimao_reto", col, pivo=(-95, 40.5, zd), parent=e)
    # plataforma com 3 degraus (0,1875/0,27) e corrimão de borda
    m = Malha(); px0, px1, py0, py1 = -128.0, -122.0, 37.0, 42.0; zt = zd + 3 * ESPELHO
    caixa_xy(m, px0, px1, py0, py1, zd - 0.02, zt, M("skate"))
    escada_reta(m, px1, (py0 + py1) / 2, (-1, 0), 5.0, zd, 3, M("skate"), mureta=False)
    for y in (py0 + 0.4, py1 - 0.4):
        m.caixa(px1 + 0.4, y, zd + 0.0, 0.05, 0.05, 0.9, M("metal"))
    m.objeto("Skate_plataforma_degraus", col, pivo=(px1, (py0 + py1) / 2, zd), parent=e)
    # mureta de contenção nos lados da rua (norte e oeste), 0,45 m
    m = Malha()
    caixa_xy(m, -129.0, -84.0, 77.2, 77.5, zd, zd + 0.45, M("pedra"))
    caixa_xy(m, -129.0, -128.7, 46.0, 77.5, zd, zd + 0.45, M("pedra"))
    m.objeto("Skate_mureta", col, pivo=(-106, 77.3, zd), parent=e)
    print("skate ok")

# ------------------------------------------------------------------ quadra de basquete + vestiário (canto superior direito)
def etapa_quadra():
    col = col_raiz("Quadra_basquete")
    cx, cy = 110.0, 58.0; zq = Z_CALC + 0.02
    e = empty("Quadra_basquete", (cx, cy, Z_CALC), col)
    m = Malha()
    caixa_xy(m, cx - 9.5, cx + 9.5, cy - 16.0, cy + 16.0, Z_CALC - 0.05, zq, M("quadra_borda"))
    caixa_xy(m, cx - 7.5, cx + 7.5, cy - 14.0, cy + 14.0, zq, zq + 0.004, M("quadra_azul"))
    zl = zq + 0.008; w = 0.05
    def linha(x0, x1, y0, y1): caixa_xy(m, x0, x1, y0, y1, zq, zl, M("faixa"))
    linha(cx - 7.5, cx + 7.5, cy - 14.0, cy - 14.0 + w); linha(cx - 7.5, cx + 7.5, cy + 14.0 - w, cy + 14.0)
    linha(cx - 7.5, cx - 7.5 + w, cy - 14.0, cy + 14.0); linha(cx + 7.5 - w, cx + 7.5, cy - 14.0, cy + 14.0)
    linha(cx - 7.5, cx + 7.5, cy - w / 2, cy + w / 2)
    def arco(c, r, a0, a1, n, mt=M("faixa"), z=zl):
        for i in range(n):
            t0 = a0 + (a1 - a0) * i / n; t1 = a0 + (a1 - a0) * (i + 1) / n
            p0, p1 = c + V(math.cos(t0), math.sin(t0)) * r, c + V(math.cos(t1), math.sin(t1)) * r
            q0, q1 = c + V(math.cos(t0), math.sin(t0)) * (r - w), c + V(math.cos(t1), math.sin(t1)) * (r - w)
            m.add([(p0.x, p0.y, z), (p1.x, p1.y, z), (q1.x, q1.y, z), (q0.x, q0.y, z)], [(3, 2, 1, 0)], mt)
    # círculo central vermelho preenchido
    pts = [V(cx, cy) + V(math.cos(2 * math.pi * i / 32), math.sin(2 * math.pi * i / 32)) * 1.8 for i in range(32)]
    ngon_tri(m, pts, zq + 0.006, M("quadra_verm")); arco(V(cx, cy), 1.8, 0, 2 * math.pi, 32)
    for sg in (-1, 1):
        yb = cy + sg * 14.0; ylf = yb - sg * 5.8
        # garrafão vermelho + linhas
        y0_, y1_ = sorted((yb, ylf))
        caixa_xy(m, cx - 2.45, cx + 2.45, y0_, y1_, zq, zq + 0.006, M("quadra_verm"))
        linha(cx - 2.45, cx - 2.45 + w, y0_, y1_); linha(cx + 2.45 - w, cx + 2.45, y0_, y1_); linha(cx - 2.45, cx + 2.45, ylf - w / 2, ylf + w / 2)
        arco(V(cx, ylf), 1.8, math.pi if sg > 0 else 0, 2 * math.pi if sg > 0 else math.pi, 16)
        # linha de 3 pontos: retas a 0,9 m da lateral + arco r 6,75 do centro da cesta
        cesta = V(cx, yb - sg * 1.575); a_lim = math.acos(6.6 / 6.75)
        yr = cesta.y - sg * 6.75 * math.sin(a_lim)
        for xx in (cx - 6.6, cx + 6.6):
            linha(xx - w / 2, xx + w / 2, *sorted((yb, yr)))
        if sg > 0: arco(cesta, 6.75, math.pi + a_lim, 2 * math.pi - a_lim, 24)
        else: arco(cesta, 6.75, a_lim, math.pi - a_lim, 24)
        # tabela: poste atrás da linha de fundo, braço, tabela 1,80 × 1,05 (base a 2,90), aro a 3,05
        yp = yb + sg * 1.0; yt = yb - sg * 1.2
        m.caixa(cx, yp, zq, 0.2, 0.2, 3.5, M("metal_cinza"))
        caixa_xy(m, cx - 0.08, cx + 0.08, *sorted((yp, yt)), zq + 3.3, zq + 3.42, M("metal_cinza"))
        caixa_xy(m, cx - 0.9, cx + 0.9, yt - 0.03, yt + 0.03, zq + 2.90, zq + 3.95, M("tabela"))
        caixa_xy(m, cx - 0.3, cx + 0.3, yt - sg * 0.035, yt - sg * 0.04, zq + 3.05, zq + 3.50, M("quadra_verm"))
        ca = V(cx, yt - sg * (0.15 + 0.225))
        arco(ca, 0.245, 0, 2 * math.pi, 16, M("aro"), z=zq + 3.05)
        caixa_xy(m, cx - 0.05, cx + 0.05, *sorted((yt, yt - sg * 0.15)), zq + 3.02, zq + 3.06, M("aro"))
    m.objeto("Quadra_piso_tabelas", col, pivo=(cx, cy, Z_CALC), parent=e)
    # alambrado só atrás das tabelas (+ retornos de 5 m nos cantos), 4 m
    m = Malha(); Hf = 4.0
    trechos = [((cx - 9.5, cy - 16.0), (cx + 9.5, cy - 16.0)), ((cx - 9.5, cy + 16.0), (cx + 9.5, cy + 16.0)),
               ((cx - 9.5, cy - 16.0), (cx - 9.5, cy - 11.0)), ((cx + 9.5, cy - 16.0), (cx + 9.5, cy - 11.0)),
               ((cx - 9.5, cy + 16.0), (cx - 9.5, cy + 11.0)), ((cx + 9.5, cy + 16.0), (cx + 9.5, cy + 11.0))]
    for a, b in trechos:
        a, b = V(*a), V(*b); Lg = (b - a).length; n = max(1, int(math.ceil(Lg / 2.5))); d = (b - a).normalized(); t = V(-d.y, d.x)
        for i in range(n + 1):
            p = a.lerp(b, i / n); m.cilindro(p.x, p.y, zq, 0.04, Hf, M("metal_cinza"), n=8)
        ang = math.atan2(d.y, d.x); mm = (a + b) / 2
        m.caixa(mm.x, mm.y, zq + Hf - 0.05, Lg, 0.05, 0.05, M("metal_cinza"), rot=ang)
        q = [a - t * 0.0, b - t * 0.0]
        m.add([(a.x, a.y, zq + 0.05), (b.x, b.y, zq + 0.05), (b.x, b.y, zq + Hf - 0.05), (a.x, a.y, zq + Hf - 0.05)], [(0, 1, 2, 3), (3, 2, 1, 0)], M("alambrado"))
    m.objeto("Quadra_alambrado", col, pivo=(cx, cy, zq), parent=e)
    # vestiário/depósito amarelo ao sul da quadra
    vx0, vx1, vy0, vy1 = 114.5, 127.5, 31.0, 40.0; hv = 3.2
    m = Malha(); caixa_xy(m, vx0, vx1, vy0, vy1, Z_CALC - 0.02, Z_CALC + hv, M("amarelo"))
    caixa_xy(m, vx0 - 0.2, vx1 + 0.2, vy0 - 0.2, vy1 + 0.2, Z_CALC + hv, Z_CALC + hv + 0.2, M("laje"))
    caixa_xy(m, vx0 - 0.2, vx1 + 0.2, vy0 - 0.2, vy1 + 0.2, Z_CALC + hv + 0.2, Z_CALC + hv + 0.6, M("amarelo"))
    caixa_xy(m, vx0 + 0.1, vx1 - 0.1, vy0 + 0.1, vy1 - 0.1, Z_CALC + hv + 0.2, Z_CALC + hv + 0.61, M("laje"))
    porta_quad(m, 'y', vx0, 34.0, Z_CALC, -1, M("porta_cinza")); porta_quad(m, 'y', vx0, 37.5, Z_CALC, -1, M("porta_cinza"))
    for s in (117.5, 121.0, 124.5): janela_quad(m, 'x', vy0, s, Z_CALC + 1.4, -1); janela_quad(m, 'x', vy1, s, Z_CALC + 1.4, 1)
    m.cilindro(124.5, 36.0, Z_CALC + hv + 0.2, 0.62, 0.95, M("caixa_agua"), n=16)
    m.objeto("Vestiario_quadra", col, pivo=((vx0 + vx1) / 2, (vy0 + vy1) / 2, Z_CALC), parent=e)
    print("quadra ok")

# ------------------------------------------------------------------ barracas (lateral direita) + mesas
def barraca(col, nome, cx, cy, w, d, telhado, cor_parede):
    """quiosque com bancada voltada para o oeste (passeio): fundo e laterais 2,6 m, bancada 1,05 m, porta lateral de 0,9 m."""
    e = empty(nome, (cx, cy, Z_CALC), col); m = Malha(); h = 2.6; esp = 0.15
    x0, x1, y0, y1 = cx - w / 2, cx + w / 2, cy - d / 2, cy + d / 2
    caixa_xy(m, x0 - 0.3, x1 + 0.3, y0 - 0.3, y1 + 0.3, Z_CALC - 0.02, Z_CALC + 0.06, M("concreto"))
    zb = Z_CALC + 0.06
    parede(m, 'y', x1 - esp / 2, y0, y1, zb, zb + h, esp, [], cor_parede, M("interior"), ext_pos=True)
    parede(m, 'x', y0 + esp / 2, x0, x1, zb, zb + h, esp, [(x1 - 1.6, x1 - 0.7, zb, zb + 2.1)], cor_parede, M("interior"), ext_pos=False)
    parede(m, 'x', y1 - esp / 2, x0, x1, zb, zb + h, esp, [], cor_parede, M("interior"), ext_pos=True)
    caixa_xy(m, x0, x0 + 0.6, y0 + esp, y1 - esp, zb, zb + 1.05 - 0.05, cor_parede)       # frente da bancada
    caixa_xy(m, x0 - 0.15, x0 + 0.65, y0, y1, zb + 1.0, zb + 1.05, M("madeira2"))          # tampo
    caixa_xy(m, x0, x0 + esp, y0, y1, zb + h - 0.45, zb + h, cor_parede)                  # testeira
    caixa_xy(m, x0, x1, y0, y1, zb + h, zb + h + 0.08, M("laje"))
    m.objeto(nome + "_corpo", col, pivo=(cx, cy, Z_CALC), parent=e)
    m = Malha(); zt = zb + h + 0.08
    if telhado == "lona_amarela":
        telhado_2aguas(m, x0, x1, y0, y1, zt, 0.5, 0.45, M("lona_amarela"), eixo='y')
    elif telhado == "metal":
        m.add([(x0 - 0.9, y0 - 0.4, zt + 0.15), (x1 + 0.4, y0 - 0.4, zt + 0.45), (x1 + 0.4, y1 + 0.4, zt + 0.45), (x0 - 0.9, y1 + 0.4, zt + 0.15)], [(0, 1, 2, 3), (3, 2, 1, 0)], M("telha_metal"))
    else:   # tenda listrada vermelho/branco
        x0b, x1b, y0b, y1b = x0 - 0.9, x1 + 0.4, y0 - 0.4, y1 + 0.4; top = ((x0b + x1b) / 2, (y0b + y1b) / 2, zt + 1.3)
        base = [(x0b, y0b), (x1b, y0b), (x1b, y1b), (x0b, y1b)]
        for i in range(4):
            a, b = Vector(base[i]), Vector(base[(i + 1) % 4]); n = 8
            for k in range(n):
                p0, p1 = a.lerp(b, k / n), a.lerp(b, (k + 1) / n)
                mt = M("lona_verm") if k % 2 == 0 else M("lona_branca")
                m.add([(p0.x, p0.y, zt), (p1.x, p1.y, zt), top], [(0, 1, 2), (2, 1, 0)], mt)
                m.add([(p0.x, p0.y, zt), (p1.x, p1.y, zt), (p1.x, p1.y, zt - 0.35), (p0.x, p0.y, zt - 0.35)], [(0, 1, 2, 3), (3, 2, 1, 0)], mt)
    m.objeto(nome + "_cobertura", col, pivo=(cx, cy, zt), parent=e)
    return e

def mesa_redonda(col, nome, x, y, guarda_sol, cor):
    e = empty(nome, (x, y, Z_CALC), col); m = Malha()
    m.cilindro(x, y, Z_CALC, 0.08, 0.72, M("metal"), n=8); m.cilindro(x, y, Z_CALC + 0.72, 0.5, 0.04, M("madeira2"), n=20)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; px, py = x + math.cos(a) * 0.85, y + math.sin(a) * 0.85
        m.cilindro(px, py, Z_CALC, 0.05, ASSENTO - 0.04, M("metal"), n=6); m.cilindro(px, py, Z_CALC + ASSENTO - 0.04, 0.2, 0.04, M("madeira2"), n=14)
    if guarda_sol:
        m.cilindro(x, y, Z_CALC + 0.76, 0.025, 1.6, M("metal_cinza"), n=6)
        for k in range(8):
            a0, a1 = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
            m.add([(x, y, Z_CALC + 2.45), (x + math.cos(a0) * 1.3, y + math.sin(a0) * 1.3, Z_CALC + 2.05), (x + math.cos(a1) * 1.3, y + math.sin(a1) * 1.3, Z_CALC + 2.05)],
                  [(0, 1, 2), (2, 1, 0)], cor if k % 2 == 0 else M("lona_branca"))
    m.objeto(nome + "_peca", col, pivo=(x, y, Z_CALC), parent=e)

def etapa_barracas():
    col = col_raiz("Barracas")
    barraca(col, "Barraca_cachorro_quente", 129.5, 15.0, 4.0, 5.0, "lona_amarela", M("amarelo"))
    barraca(col, "Barraca_bebidas", 134.0, -4.8, 4.0, 5.0, "metal", M("hall_creme"))
    barraca(col, "Barraca_conserto_pipa", 136.0, -17.6, 4.0, 6.0, "listrada", M("lona_branca"))
    for i, (x, y, gs) in enumerate([(125.0, -9.5, True), (125.5, -15.5, False), (121.0, -12.5, False), (126.5, -23.0, True), (121.5, -20.0, False)]):
        mesa_redonda(col, f"Mesa_barracas_{i + 1}", x, y, gs, M("lona_verm") if i % 2 else M("lona_amarela"))
    print("barracas ok")

# ------------------------------------------------------------------ canto inferior esquerdo: pergolado, praça redonda, zeladoria
def etapa_canto_sudoeste():
    col = col_raiz("Canto_sudoeste")
    # pergolado de madeira 10 × 7 m
    cx, cy, w, d, h = -124.0, -55.0, 10.0, 7.0, 3.0
    e = empty("Pergolado", (cx, cy, Z_CALC), col); m = Malha()
    for sx in (-w / 2, -w / 6, w / 6, w / 2):
        for sy in (-d / 2, d / 2):
            caixa_xy(m, cx + sx - 0.11, cx + sx + 0.11, cy + sy - 0.11, cy + sy + 0.11, Z_CALC, Z_CALC + h, M("madeira"))
    for sy in (-d / 2, d / 2):
        caixa_xy(m, cx - w / 2 - 0.5, cx + w / 2 + 0.5, cy + sy - 0.08, cy + sy + 0.08, Z_CALC + h, Z_CALC + h + 0.28, M("madeira"))
    k = -d / 2 - 0.4
    while k <= d / 2 + 0.41:
        caixa_xy(m, cx - w / 2 - 0.5, cx + w / 2 + 0.5, cy + k - 0.04, cy + k + 0.04, Z_CALC + h + 0.28, Z_CALC + h + 0.42, M("madeira2")); k += 0.55
    k = -w / 2 - 0.3
    while k <= w / 2 + 0.31:
        caixa_xy(m, cx + k - 0.04, cx + k + 0.04, cy - d / 2 - 0.5, cy + d / 2 + 0.5, Z_CALC + h + 0.42, Z_CALC + h + 0.52, M("madeira")); k += 1.0
    m.objeto("Pergolado_estrutura", col, pivo=(cx, cy, Z_CALC), parent=e)
    mesa_bancos("Pergolado_mesa_1", V(cx - 2.2, cy), 0.0, col, e)
    mesa_bancos("Pergolado_mesa_2", V(cx + 2.2, cy), 0.0, col, e)
    # praça redonda com canteiro-banco central (mureta a 0,48 m = assento) e árvore grande
    rx, ry, R = -104.0, -66.0, 11.0
    e2 = empty("Praca_redonda", (rx, ry, Z_CALC), col); m = Malha()
    pts = [V(rx, ry) + V(math.cos(2 * math.pi * i / 64), math.sin(2 * math.pi * i / 64)) * R for i in range(64)]
    ngon_tri(m, pts, Z_CALC + 0.012, M("passeio"))
    for rr in (R, R * 0.62):
        for i in range(64):
            a0, a1 = 2 * math.pi * i / 64, 2 * math.pi * (i + 1) / 64
            m.add([(rx + math.cos(a0) * rr, ry + math.sin(a0) * rr, Z_CALC + 0.025), (rx + math.cos(a1) * rr, ry + math.sin(a1) * rr, Z_CALC + 0.025),
                   (rx + math.cos(a1) * (rr - 0.35), ry + math.sin(a1) * (rr - 0.35), Z_CALC + 0.025), (rx + math.cos(a0) * (rr - 0.35), ry + math.sin(a0) * (rr - 0.35), Z_CALC + 0.025)], [(0, 1, 2, 3)], M("piso"))
    m.cilindro(rx, ry, Z_CALC, 3.0, ASSENTO, M("pedra"), n=40)
    pts2 = [V(rx, ry) + V(math.cos(2 * math.pi * i / 40), math.sin(2 * math.pi * i / 40)) * 2.65 for i in range(40)]
    ngon_tri(m, pts2, Z_CALC + ASSENTO + 0.002, M("terra"))
    m.objeto("Praca_redonda_piso_canteiro", col, pivo=(rx, ry, Z_CALC), parent=e2)
    ob = inst("Praca_redonda_arvore", "LIB_Arvore_B", V(rx, ry), col, h=10.5, parent=e2); ob.location.z = Z_CALC + ASSENTO
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        inst(f"Praca_redonda_poste_{k + 1}", "LIB_Poste_globo", V(rx + math.cos(a) * 8.5, ry + math.sin(a) * 8.5), col, rot=0, parent=e2)
        for j, da in enumerate((-0.28, 0.28)):
            aa = a + math.pi / 4 + da; p = V(rx + math.cos(aa) * 8.4, ry + math.sin(aa) * 8.4)
            inst(f"Praca_redonda_banco_{k + 1}{'ab'[j]}", "LIB_Banco", p, col, rot=aa + math.pi / 2, parent=e2)
    # zeladoria / banheiros (casinha de telha) no canto
    zx0, zx1, zy0, zy1 = -142.0, -134.0, -80.5, -73.5; hz = 2.9
    e3 = empty("Zeladoria_banheiros", ((zx0 + zx1) / 2, (zy0 + zy1) / 2, Z_CALC), col); m = Malha()
    caixa_xy(m, zx0, zx1, zy0, zy1, Z_CALC - 0.02, Z_CALC + hz, M("hall_creme"))
    porta_quad(m, 'y', zx1, -77.9, Z_CALC, 1, M("porta_cinza")); porta_quad(m, 'y', zx1, -75.6, Z_CALC, 1, M("porta_cinza"))
    janela_quad(m, 'x', zy1, -138.0, Z_CALC + 1.6, 1)
    telhado_4aguas(m, zx0, zx1, zy0, zy1, Z_CALC + hz, 0.5, 0.6, M("telha"))
    m.objeto("Zeladoria_corpo", col, pivo=((zx0 + zx1) / 2, (zy0 + zy1) / 2, Z_CALC), parent=e3)
    # jardineira elevada (sudeste), mureta 0,48 m = assento
    jx, jy = 92.8, -63.8
    e4 = empty("Jardineira_sudeste", (jx, jy, Z_CALC), col); m = Malha()
    ptsj = rect_arred(jx - 8, jx + 8, jy - 3.5, jy + 3.5, 1.0, 4)
    m.prisma(ptsj, Z_CALC - 0.02, Z_CALC + ASSENTO, M("pedra"))
    ngon_tri(m, offset_poly(anti_horario(ptsj), -0.3), Z_CALC + ASSENTO + 0.003, M("terra"))
    m.objeto("Jardineira_mureta", col, pivo=(jx, jy, Z_CALC), parent=e4)
    for i, (dx, dy) in enumerate([(-5.5, 0), (-2.5, 1.2), (0.5, -1.0), (3.5, 1.0), (6.0, -0.5), (-4, -1.5), (1.8, 1.6)]):
        ob = inst(f"Jardineira_planta_{i + 1}", rng.choice(["LIB_Flores_1", "LIB_Flores_2", "LIB_Flores_3", "LIB_Arbusto_A"]), V(jx + dx, jy + dy), col, h=rng.uniform(0.8, 1.3), parent=e4)
        ob.location.z = Z_CALC + ASSENTO
    for i, dx in enumerate((-2.0, 4.5)):
        ob = palmeira(f"Jardineira_palmeira_{i + 1}", V(jx + dx, jy), col, h=5.5, parent=e4); ob.location.z = Z_CALC + ASSENTO
    print("canto sudoeste + jardineira ok")

# ------------------------------------------------------------------ mobiliário do passeio (postes de praça, bancos, lixeiras)
def pontos_ao_longo(poly, passo, inicio=0.0):
    out = []; s = inicio; acum = 0.0; k = len(poly)
    for i in range(k):
        a, b = poly[i], poly[(i + 1) % k]; Lg = (b - a).length
        while s < acum + Lg:
            t = (s - acum) / max(Lg, 1e-6); p = a.lerp(b, t); d = (b - a).normalized()
            out.append((p, d)); s += passo
        acum += Lg
    return out

def etapa_mobiliario():
    carregar_alturas()
    col = col_raiz("Mobiliario")
    Cp = campao_poly()
    cant = [anti_horario([V(x, y) for x, y in q]) for q in json.load(open(os.path.join(L.GER, "canteiros_finais.json")))]
    obst = [(c["x0"] - 0.5, c["x1"] + 0.5, c["y0"] - 0.5, c["y1"] + 0.5) for c in C.values()]
    def livre(p, r=0.9):
        if any(x0 <= p.x <= x1 and y0 <= p.y <= y1 for x0, x1, y0, y1 in obst): return False
        return all(not dentro(p, q) and dist_poly(p, q) > r for q in cant)
    escadas = [V(x, y) for x, y in json.load(open(os.path.join(L.GER, "escadarias.json")))]
    n_p = n_b = n_l = 0
    # postes de luz a 0,7 m da borda do campão, a cada 20 m
    for p, d in pontos_ao_longo(offset_poly(Cp, 0.7), 20.0, 5.0):
        if any((p - e).length < 8 for e in escadas): continue
        inst(f"Poste_praca_{n_p + 1:03d}", "LIB_Poste_globo", p, col, rot=0, z=Z_CALC + 0.02); n_p += 1
    # bancos de costas para o canteiro, de frente para o campão (3,0 m da borda), a cada 13 m
    for p, d in pontos_ao_longo(offset_poly(Cp, 3.0), 13.0, 11.0):
        if any((p - e).length < 6 for e in escadas): continue
        if not livre(p, 0.4): continue
        frente = V(-d.y, d.x)          # esquerda do polígono anti-horário = para dentro (campão)
        rot = math.atan2(frente.y, frente.x) - math.pi / 2
        inst(f"Banco_passeio_{n_b + 1:03d}", "LIB_Banco", p, col, rot=rot, z=Z_CALC + 0.02); n_b += 1
        if n_b % 2 == 0:
            q = p + d * 1.4
            inst(f"Lixeira_{n_l + 1:03d}", "LIB_Lixeira", q, col, rot=0, z=Z_CALC + 0.02); n_l += 1
    # bancos voltados para skate, quadra, barracas e acesso sul
    extras = [(-110.0, 30.2, 0.0), (-100.0, 30.2, 0.0), (-90.0, 30.2, 0.0),           # sul do skate, de frente para o skate (norte)
              (98.8, 50.0, -math.pi / 2), (98.8, 58.0, -math.pi / 2), (98.8, 66.0, -math.pi / 2),   # oeste da quadra, de frente para leste
              (118.0, 2.0, -math.pi / 2), (118.0, -26.0, -math.pi / 2),                  # perto das barracas
              (-19.5, -72.0, -math.pi / 2), (-19.5, -78.0, -math.pi / 2), (1.5, -72.0, math.pi / 2), (1.5, -78.0, math.pi / 2),   # acesso principal
              (-12.0, 57.0, math.pi), (10.0, 57.0, math.pi)]                            # frente do Hall, de frente para o campão
    for x, y, r in extras:
        inst(f"Banco_{n_b + 1:03d}", "LIB_Banco", V(x, y), col, rot=r, z=Z_CALC); n_b += 1
        if n_b % 3 == 0:
            inst(f"Lixeira_{n_l + 1:03d}", "LIB_Lixeira", V(x + 1.4 * math.cos(r), y + 1.4 * math.sin(r)), col, rot=0, z=Z_CALC); n_l += 1
    for x, y in [(-20.5, -63.0), (2.5, -63.0), (-20.5, -83.0), (2.5, -83.0), (-12.0, 60.5), (10.0, 60.5), (-100, 28.5), (98.0, 44.0), (98.0, 72.0), (119.0, -30.0), (119.0, 8.0)]:
        inst(f"Poste_praca_{n_p + 1:03d}", "LIB_Poste_globo", V(x, y), col, rot=0, z=Z_CALC); n_p += 1
    print("mobiliário: postes", n_p, "bancos", n_b, "lixeiras", n_l)

# ------------------------------------------------------------------ casas e lojas do contorno + postes e árvores de rua
CORES_CASA = ["#e8836b", "#f2c14e", "#9cc9e6", "#f0a35a", "#f3e7d3", "#e9a3a0", "#b8d08d", "#f6d5a3", "#d98a7a", "#bfd9ea", "#f4f1ea", "#7fb7c9"]

def casa(col, nome, x0, x1, y0, y1, frente, andares, cor, telhado, loja):
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    e = empty(nome, (cx, cy, Z_CALC), col)
    mp = mat("Casa_" + cor.strip("#"), cor_srgb(cor)); h = andares * 3.0
    m = Malha(); caixa_xy(m, x0, x1, y0, y1, Z_CALC - 0.02, Z_CALC + h, mp)
    eixo = 'x' if frente in ("N", "S") else 'y'
    pos = {"N": y1, "S": y0, "E": x1, "W": x0}[frente]; sgn = 1 if frente in ("N", "E") else -1
    a, b = (x0, x1) if eixo == 'x' else (y0, y1)
    comp = b - a; nj = max(1, int(comp // 3.0)); passo = comp / nj
    for k in range(andares):
        for j in range(nj):
            s = a + passo * (j + 0.5)
            if k == 0 and j == nj // 2:
                if loja:
                    if eixo == 'x': caixa_xy(m, s - 1.6, s + 1.6, pos + sgn * 0.01, pos + sgn * 0.08, Z_CALC, Z_CALC + 2.7, M("enrolar"))
                    else: caixa_xy(m, pos + sgn * 0.01, pos + sgn * 0.08, s - 1.6, s + 1.6, Z_CALC, Z_CALC + 2.7, M("enrolar"))
                else:
                    porta_quad(m, eixo, pos, s, Z_CALC, sgn)
                continue
            if k == 0 and loja and abs(j - nj // 2) == 1: continue
            janela_quad(m, eixo, pos, s, Z_CALC + k * 3.0 + 1.0, sgn)
    # janelas laterais/fundos (cenográficas) em casas de 2+ andares
    if telhado == "telha":
        m.objeto(nome + "_paredes", col, pivo=(cx, cy, Z_CALC), parent=e); m = Malha()
        if rng.random() < 0.6: telhado_4aguas(m, x0, x1, y0, y1, Z_CALC + h, 0.45, 0.6, M("telha"))
        else: telhado_2aguas(m, x0, x1, y0, y1, Z_CALC + h, 0.45, 0.6, M("telha"), eixo=eixo, m_oitao=mp)
        m.objeto(nome + "_telhado", col, pivo=(cx, cy, Z_CALC + h), parent=e)
    else:
        caixa_xy(m, x0, x1, y0, y1, Z_CALC + h, Z_CALC + h + 0.12, M("laje"))
        for (qa, qb, qc, qd) in [(x0, x1, y0, y0 + 0.15), (x0, x1, y1 - 0.15, y1), (x0, x0 + 0.15, y0, y1), (x1 - 0.15, x1, y0, y1)]:
            caixa_xy(m, qa, qb, qc, qd, Z_CALC + h, Z_CALC + h + 0.7, mp)
        m.objeto(nome + "_paredes", col, pivo=(cx, cy, Z_CALC), parent=e)
        m = Malha(); r = 0.45 + 0.05 * h
        px_, py_ = cx + rng.uniform(-0.25, 0.25) * (x1 - x0), cy + rng.uniform(-0.25, 0.25) * (y1 - y0)
        m.cilindro(px_, py_, Z_CALC + h + 0.12, r, 0.9, M("caixa_agua"), n=16); m.cilindro(px_, py_, Z_CALC + h + 1.02, r * 1.04, 0.06, M("caixa_agua"), n=16)
        m.objeto(nome + "_caixa_dagua", col, pivo=(px_, py_, Z_CALC + h + 0.12), parent=e)
    return e

def etapa_cidade():
    carregar_alturas()
    col = col_raiz("Contorno_urbano")
    tn, ts, tw, te = TRANSV["N"], TRANSV["S"], TRANSV["W"], TRANSV["E"]
    # frentes de lote: (lado da casa voltado para, linha da fachada, início, fim, ruas transversais a evitar)
    f_n = YN + RUA / 2 + CALC; f_s = YS - RUA / 2 - CALC; f_w = XW - RUA / 2 - CALC; f_e = XE + RUA / 2 + CALC
    frentes = [("S", f_n, -LIMX + 2, LIMX - 2, [XW, XE, tn]), ("N", f_s, -LIMX + 2, LIMX - 2, [XW, XE, ts]),
               ("E", f_w, f_s + LOTE + 2, f_n - LOTE - 2, [tw]), ("W", f_e, f_s + LOTE + 2, f_n - LOTE - 2, [te])]
    n = 0
    for frente, linha, a, b, evitar in frentes:
        s = a
        while s < b - 6:
            larg = rng.uniform(7.0, 11.5)
            if s + larg > b: larg = b - s
            if larg < 6: break
            if any(s - (RUA / 2 + CALC) < c < s + larg + (RUA / 2 + CALC) for c in evitar):
                c = min(evitar, key=lambda c: abs(c - s)); s = max(s + 1.0, c + RUA / 2 + CALC + 0.3); continue
            prof = rng.uniform(10.0, 13.0); andares = rng.choices([1, 2, 3], [0.35, 0.5, 0.15])[0]
            cor = rng.choice(CORES_CASA); tel = "telha" if rng.random() < 0.55 else "laje"
            loja = frente in ("S", "N") and rng.random() < 0.35
            if frente == "S": x0, x1, y0, y1 = s, s + larg, linha, linha + prof
            elif frente == "N": x0, x1, y0, y1 = s, s + larg, linha - prof, linha
            elif frente == "E": x0, x1, y0, y1 = linha - prof, linha, s, s + larg
            else: x0, x1, y0, y1 = linha, linha + prof, s, s + larg
            casa(col, f"Casa_{n + 1:03d}", x0, x1, y0, y1, frente, andares, cor, tel, loja); n += 1
            s += larg + rng.uniform(0.0, 0.6)
    # árvores e postes de rua: calçadas das casas e beira da praça
    narv = npost = 0
    def arv_rua(p):
        nonlocal narv
        ob = arvore_copa(f"Arvore_rua_{narv + 1:03d}", p, col, rng.uniform(5.0, 6.5)); ob.location.z = Z_CALC; narv += 1
    def poste(p, yaw):
        nonlocal npost
        ob = inst(f"Poste_rua_{npost + 1:03d}", "LIB_Poste_rua_caixa" if npost % 6 == 5 else "LIB_Poste_rua", p, col, rot=yaw); ob.location.z = Z_CALC; npost += 1
    cruz_s = {"S": [XW, XE, tn], "N": [XW, XE, ts], "E": [tw], "W": [te]}
    for lado, base, a, b in [("S", YN + RUA / 2 + 1.0, -LIMX + 4, LIMX - 4), ("N", YS - RUA / 2 - 1.0, -LIMX + 4, LIMX - 4),
                             ("E", XW - RUA / 2 - 1.0, YS + 8, YN - 8), ("W", XE + RUA / 2 + 1.0, YS + 8, YN - 8)]:
        s = a
        while s < b:
            if not any(abs(s - c) < RUA / 2 + CALC + 3.5 for c in cruz_s[lado]):
                p = V(s, base) if lado in ("S", "N") else V(base, s)
                if rng.random() < 0.8: arv_rua(p)
            s += rng.uniform(11, 15)
        s = a + 6
        while s < b:
            if not any(abs(s - c) < RUA / 2 + CALC + 2.0 for c in cruz_s[lado]):
                if lado == "S": p, yaw = V(s, YN + RUA / 2 + 0.5), -math.pi / 2
                elif lado == "N": p, yaw = V(s, YS - RUA / 2 - 0.5), math.pi / 2
                elif lado == "E": p, yaw = V(XW - RUA / 2 - 0.5, s), 0.0
                else: p, yaw = V(XE + RUA / 2 + 0.5, s), math.pi
                poste(p, yaw)
            s += 30.0
    # postes na beira da praça (do lado de dentro do meio-fio), braço para a rua; nunca na frente de acesso/travessia
    eixo_transv = {"N": tn, "S": ts, "W": tw, "E": te}
    for lado in ("N", "S", "W", "E"):
        a, b = (PX0 + 8, PX1 - 8) if lado in ("N", "S") else (PY0 + 8, PY1 - 8)
        s = a + 9
        while s < b:
            if abs(s - eixo_transv[lado]) < RUA / 2 + 6.0 or (lado == "S" and -18.0 < s < 1.0):
                s += 3.0; continue
            if lado == "N": p, yaw = V(s, PY1 - 0.6), math.pi / 2
            elif lado == "S": p, yaw = V(s, PY0 + 0.6), -math.pi / 2
            elif lado == "W": p, yaw = V(PX0 + 0.6, s), math.pi
            else: p, yaw = V(PX1 - 0.6, s), 0.0
            poste(p, yaw); s += 30.0
    print("contorno: casas", n, "árvores de rua", narv, "postes de rua", npost)

# ------------------------------------------------------------------ marcadores da planta técnica (lançamento de pipa, rota cronometrável)
def etapa_marcadores():
    col = col_raiz("Planta_tecnica_marcadores")
    for i, (x, y) in enumerate([(-50, 0), (0, -20), (0, 15), (50, 5), (-25, 30), (30, -35)]):
        e = empty(f"Lancamento_pipa_{i + 1}", (x, y, Z_CAMPO), col); e.empty_display_type = 'SINGLE_ARROW'; e.empty_display_size = 3.0
    e = empty("Rota_direta_inicio_rua_sul", (-8.0, YS, Z_ASF), col); e.empty_display_type = 'SPHERE'
    e = empty("Rota_direta_fim_rua_norte", (-7.0, YN, Z_ASF), col); e.empty_display_type = 'SPHERE'
    e = empty("Zona_de_voo_livre", (0.0, 0.0, Z_CAMPO), col); e.empty_display_type = 'CIRCLE'; e.empty_display_size = 40.0
    print("marcadores ok")

ETAPAS = {"biblioteca": etapa_biblioteca, "chao": etapa_chao, "campao": etapa_campao, "canteiros": etapa_canteiros,
          "vegetacao": etapa_vegetacao, "hall": etapa_hall, "pavilhao": etapa_pavilhao, "skate": etapa_skate, "quadra": etapa_quadra,
          "barracas": etapa_barracas, "sudoeste": etapa_canto_sudoeste, "mobiliario": etapa_mobiliario, "cidade": etapa_cidade,
          "marcadores": etapa_marcadores}

def etapa(nome):
    global rng
    rng = random.Random(21 + list(ETAPAS).index(nome)); L.rng.seed(77 + list(ETAPAS).index(nome))
    if nome != "biblioteca": carregar_alturas()
    ETAPAS[nome]()
    bpy.context.view_layer.update()
