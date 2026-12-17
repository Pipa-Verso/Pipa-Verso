# Escadas externas de ferro (30/09/2026, item 5 do Eduardo; referência: escada de emergência em zigue-zague encostada na
# parede, com patamares, guarda-corpo de balaústres e colunas). Modela a partir de tools/escadas_ferro_plano.json
# (EscadasFerro.Planejar no Unity). Coordenadas: Blender (X, Y, Z) = Unity (x, z, y).
# Saída: Cenario/blender_revisao/escadas_ferro.blend + Cenario/EscadasFerro/escada_<id>_<ferro|piso>.bytes (espaço Unity).
import bpy, bmesh, json, os, math, struct
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PLANO = json.load(open(os.path.join(RAIZ, "tools", "escadas_ferro_plano.json"), encoding="utf-8"))
UNI = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
SAIDA = os.path.join(UNI, "Cenario", "EscadasFerro"); os.makedirs(SAIDA, exist_ok=True)
BLEND = os.path.join(UNI, "Cenario", "blender_revisao", "escadas_ferro.blend")

def B(p): return Vector((p[0], p[2], p[1]))          # Unity (x, y, z) -> Blender
def U(x, y, z): return Vector((x, y, z))

def mat(nome, cor, rug, met):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.diffuse_color = (*cor, 1); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf: bsdf.inputs["Base Color"].default_value = (*cor, 1); bsdf.inputs["Roughness"].default_value = rug; bsdf.inputs["Metallic"].default_value = met
    return m

def caixa(bm, c, ex, ey, ez, ax, ay, az):
    """caixa centrada em c (Unity) com meios-tamanhos ex, ey, ez nos eixos ax, ay, az (Unity)"""
    vs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                vs.append(bm.verts.new(B(c + ax * (sx * ex) + ay * (sy * ey) + az * (sz * ez))))
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    for q in f:
        try: bm.faces.new([vs[i] for i in q])
        except ValueError: pass

def barra(bm, p0, p1, meia, cima=U(0, 1, 0)):
    """barra quadrada entre dois pontos (Unity), meia-espessura 'meia'"""
    d = p1 - p0; L = d.length
    if L < 1e-4: return
    a = d / L
    lado = a.cross(cima)
    if lado.length < 1e-3: lado = a.cross(U(1, 0, 0))
    lado.normalize(); up = lado.cross(a).normalized()
    caixa(bm, (p0 + p1) * 0.5, L / 2, meia, meia, a, up, lado)

def objeto(nome, bm, m, col):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); me.materials.append(m)
    return ob

def gravar(ob, arq):
    dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).to_mesh(); me.calc_loop_triangles()
    vs, ns, tris = [], [], []
    for lt in me.loop_triangles:
        base = len(vs)
        for li in reversed(lt.loops):
            v = me.vertices[me.loops[li].vertex_index].co
            nn = me.corner_normals[li].vector if hasattr(me, "corner_normals") else me.loops[li].normal
            w = ob.matrix_world @ v; nw = (ob.matrix_world.to_3x3() @ nn).normalized()
            vs.append((w.x, w.z, w.y)); ns.append((nw.x, nw.z, nw.y))
        tris += [base, base + 1, base + 2]
    with open(arq, "wb") as fh:
        fh.write(struct.pack("<ii", len(vs), len(tris)))
        for v in vs: fh.write(struct.pack("<3f", *v))
        for n in ns: fh.write(struct.pack("<3f", *n))
        fh.write(struct.pack("<%di" % len(tris), *tris))
    ob.evaluated_get(dg).to_mesh_clear()

def guarda_corpo(bm, ini, fim, altura=1.0):
    """corrimão, travessa do meio, rodapé e balaústres a cada 12 cm entre ini e fim (pontos no piso/linha dos degraus)"""
    up = U(0, 1, 0)
    barra(bm, ini + up * altura, fim + up * altura, 0.022)          # corrimão
    barra(bm, ini + up * 0.08, fim + up * 0.08, 0.015)               # rodapé
    d = fim - ini; Lh = math.hypot(d.x, d.z)
    n = max(1, int(Lh / 0.12))
    for i in range(n + 1):
        p = ini + d * (i / n)
        grosso = (i == 0 or i == n or i % 8 == 0)
        barra(bm, p, p + up * altura, 0.022 if grosso else 0.008)   # montantes grossos, balaústres finos

# cena vazia para as escadas (o arquivo do varredor já foi salvo)
for _o in list(bpy.data.objects): bpy.data.objects.remove(_o)
for _c in list(bpy.data.collections): bpy.data.collections.remove(_c)
M_FERRO = mat("ferro_escada", (0.16, 0.17, 0.18), 0.55, 0.85)
M_PISO = mat("chapa_xadrez", (0.30, 0.31, 0.32), 0.45, 0.9)
for f in os.listdir(SAIDA):
    if f.endswith(".bytes"): os.remove(os.path.join(SAIDA, f))
log = []
for esc in PLANO["escadas"]:
    eid = esc["id"]; base = esc["base"]; faixa = esc["faixa"]; piso = esc["piso"]
    n = U(esc["nx"], 0, esc["nz"]); tg = U(esc["tx"], 0, esc["tz"]); up = U(0, 1, 0)
    col = bpy.data.collections.new(f"EscadaFerro_{eid}"); bpy.context.scene.collection.children.link(col)
    bmF = bmesh.new(); bmP = bmesh.new()
    segs = esc["segmentos"]
    for k, s in enumerate(segs):
        a = U(s["ax"], s["ay"], s["az"]); d = U(s["dx"], 0, s["dz"]); comp = s["comp"]; larg = s["largura"]
        lado = U(s["fx"], 0, s["fz"])                               # largura da faixa: para fora da parede deste trecho
        contorno = esc.get("contorno", False)                       # faixa única contornando o prédio (01/10/2026)
        if s["lance"]:
            nd = s["degraus"]; esp = s["espelho"]
            for i in range(nd):
                yt = a.y + (i + 1) * esp
                c = a + d * ((i + 0.5) * piso); c.y = yt - 0.015
                caixa(bmP, c, piso / 2 + 0.01, 0.015, larg / 2 - 0.04, d, up, lado)          # chapa do degrau
                # cantoneira da frente do degrau
                cf = a + d * (i * piso + 0.01); cf.y = yt - 0.035
                caixa(bmF, cf, 0.012, 0.035, larg / 2 - 0.04, d, up, lado)
            # longarinas dos dois lados, seguindo a linha dos bicos
            for sl in (-1, 1):
                off = lado * (sl * (larg / 2 - 0.02))
                p0 = a + off; p0.y = a.y - 0.09
                p1 = a + d * comp + off; p1.y = a.y + nd * esp - 0.09
                barra(bmF, p0, p1, 0.09 if False else 0.02)
                barra(bmF, p0 + U(0, -0.08, 0), p1 + U(0, -0.08, 0), 0.02)
                for i in range(0, nd, 2):                                                  # alma da longarina
                    q = a + d * ((i + 0.5) * piso) + off; q.y = a.y + (i + 0.5) * esp - 0.09
                    barra(bmF, q, q + U(0, -0.08, 0), 0.015)
            # guarda-corpo do lado de fora da faixa (a de dentro fica com o corrimão entre as faixas)
            sfora = -1 if contorno else (1 if (a - U(esc["ix"], a.y, esc["iz"])).dot(n) > faixa else -1)
            gi = a + lado * (larg / 2 - 0.03); gi.y = a.y
            gf = a + d * comp + lado * (larg / 2 - 0.03); gf.y = a.y + nd * esp
            guarda_corpo(bmF, gi, gf)
            # corrimão de parede (lado da parede, só tubo, como na referência)
            if sfora < 0:
                wi = a - lado * (larg / 2 - 0.03); wi.y = a.y + 0.9
                wf = a + d * comp - lado * (larg / 2 - 0.03); wf.y = a.y + nd * esp + 0.9
                barra(bmF, wi, wf, 0.02)
        else:
            # patamar: chapa e quadro, duas faixas de fundo
            c = a + d * (comp / 2); c.y = a.y - 0.02
            caixa(bmP, c, comp / 2, 0.02, larg / 2, d, up, lado)
            for sl in (-1, 1):
                q = a + lado * (sl * (larg / 2 - 0.02)); q.y = a.y - 0.07
                barra(bmF, q, q + d * comp, 0.025)
            for e in (0, comp):
                q = a + d * e - lado * (larg / 2); q.y = a.y - 0.07
                barra(bmF, q, q + lado * larg, 0.025)
            # colunas nos cantos de fora, até o chão (base do plano), e mão-francesa até a parede
            for e in (0.03, comp - 0.03):
                pc = a + d * e + lado * (larg / 2 - 0.03)
                p_alto = pc.copy(); p_alto.y = a.y - 0.04
                p_baixo = pc.copy(); p_baixo.y = base
                barra(bmF, p_baixo, p_alto, 0.035)
                pw = a + d * e - lado * (larg / 2 + esc["faixa"] * 0 + 0.25); pw.y = a.y - 0.6
                pa_ = a + d * e - lado * (larg / 2 - 0.05); pa_.y = a.y - 0.06
                barra(bmF, pw, pa_, 0.02)                                                   # mão-francesa na parede
            # guarda-corpo do patamar: lado de fora e a ponta livre
            ultimo = (k == len(segs) - 1)
            g0 = a + lado * (larg / 2 - 0.03); g0.y = a.y
            g1 = a + d * comp + lado * (larg / 2 - 0.03); g1.y = a.y
            guarda_corpo(bmF, g0, g1)
            ponta_livre = d * comp if (contorno or (a - U(esc["ix"], a.y, esc["iz"])).dot(tg) > 0.5) else U(0, 0, 0)
            e0 = a + ponta_livre - lado * (larg / 2 - 0.03); e0.y = a.y
            e1 = a + ponta_livre + lado * (larg / 2 - 0.03); e1.y = a.y
            entrada = (a.y - base) < 0.3                                   # degrau de entrada: a ponta é por onde se sobe
            if not ultimo and not entrada: guarda_corpo(bmF, e0, e1)
    obF = objeto(f"ferro_{eid}", bmF, M_FERRO, col); obP = objeto(f"piso_{eid}", bmP, M_PISO, col)
    gravar(obF, os.path.join(SAIDA, f"escada_{eid}_ferro.bytes")); gravar(obP, os.path.join(SAIDA, f"escada_{eid}_piso.bytes"))
    log.append(f"{eid} {esc['predio']}: {esc['lances']} lances, espelho {esc['espelho']:.3f}, ferro {len(obF.data.polygons)} faces")
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("\n".join(log)); print("salvo", BLEND)
