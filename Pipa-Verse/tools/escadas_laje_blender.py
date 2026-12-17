# Modela no Blender as escadas externas das lajes planejadas no Unity (tools/escadas_laje_plano.json).
# Alvenaria maciça até o chão (sem vão, sem laje voando), degraus com bico de concreto, patamares maciços,
# guarda-corpo de ferro (curva do Blender com espessura) no lado aberto, colunas a cada ~0,9 m, e o lado
# da laje livre no patamar de topo. Coordenadas: Blender (X, Y, Z) = Unity (x, z, y).
# Saída: .blend para o Eduardo abrir + Cenario/EscadasLaje/escada_<id>_<material>.bytes (vértices/normais/triângulos
# já no espaço do Unity) que o Unity transforma em malhas.
# Uso: blender -b --factory-startup -P tools/escadas_laje_blender.py
import bpy, bmesh, json, os, math, struct
from mathutils import Vector
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
PLANO = json.load(open(os.path.join(RAIZ, "tools", "escadas_laje_plano.json")))
SAIDA = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "EscadasLaje")
os.makedirs(SAIDA, exist_ok=True)
for f in os.listdir(SAIDA):
    if f.endswith(".bytes"): os.remove(os.path.join(SAIDA, f))
# cena limpa sem recarregar preferências (nada de factory settings: apaga extensões do Eduardo)
for _o in list(bpy.data.objects): bpy.data.objects.remove(_o)
for _c in list(bpy.data.collections): bpy.data.collections.remove(_c)
def U2B(x, y, z): return Vector((x, z, y))
def mat(nome, cor):
    m = bpy.data.materials.new(nome); m.diffuse_color = (*cor, 1); return m
M_ALV, M_PISO, M_FERRO = mat("alvenaria", (0.78, 0.72, 0.62)), mat("piso", (0.62, 0.6, 0.56)), mat("ferro", (0.12, 0.13, 0.14))

def caixa_bm(bm, centro, eixoS, eixoF, cs, cf, y0, y1):
    """caixa: centro (Unity xz), eixos no plano, meias-medidas cs/cf, alturas y0..y1"""
    vs = []
    for (a, b) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        p = centro + eixoS * (a * cs) + eixoF * (b * cf)
        vs.append(bm.verts.new(U2B(p.x, y0, p.y)));
    for (a, b) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        p = centro + eixoS * (a * cs) + eixoF * (b * cf)
        vs.append(bm.verts.new(U2B(p.x, y1, p.y)))
    f = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    for q in f: bm.faces.new([vs[i] for i in q])

def objeto(nome, bm, material, bevel=0.0):
    me = bpy.data.meshes.new(nome); bm.normal_update(); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nome, me); bpy.context.collection.objects.link(ob); me.materials.append(material)
    if bevel > 0:
        md = ob.modifiers.new("chanfro", "BEVEL"); md.width = bevel; md.segments = 1; md.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = ob; ob.select_set(True)
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier=md.name)
        ob.select_set(False)
    return ob

def perfil_lance(bm, a, d, f, base, n, e, p, larg):
    """sólido escalonado: perfil (s, y) extrudado na largura"""
    pts = [(0.0, base - 0.05)]
    for i in range(n):
        pts.append((i * p, a[1] + (i + 1) * e)); pts.append(((i + 1) * p, a[1] + (i + 1) * e))
    pts.append((n * p, base - 0.05))
    A = Vector((a[0], a[2])); D = Vector((d[0], d[1])); F = Vector((f[0], f[1]))
    lados = []
    for sinal in (-1, 1):
        loop = []
        for s, y in pts:
            q = A + D * s + F * (sinal * larg * 0.5)
            loop.append(bm.verts.new(U2B(q.x, y, q.y)))
        lados.append(loop)
    L, R_ = lados
    bm.faces.new(L); bm.faces.new(list(reversed(R_)))
    k = len(pts)
    for i in range(k):
        j = (i + 1) % k
        bm.faces.new([L[i], L[j], R_[j], R_[i]])

def tubo(nome, pontos, raio, material):
    cu = bpy.data.curves.new(nome, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = raio; cu.bevel_resolution = 2; cu.use_fill_caps = True
    sp = cu.splines.new('POLY'); sp.points.add(len(pontos) - 1)
    for i, pnt in enumerate(pontos): sp.points[i].co = (*pnt, 1)
    ob = bpy.data.objects.new(nome, cu); bpy.context.collection.objects.link(ob); cu.materials.append(material)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.convert(target='MESH')
    ob.select_set(False)
    return bpy.context.view_layer.objects.active

def gravar(ob, arq):
    """grava vértices/normais/triângulos no espaço Unity (x, y, z) = Blender (X, Z, Y); a troca de eixos inverte a ordem"""
    dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).to_mesh(); me.calc_loop_triangles()
    if hasattr(me, "calc_normals_split"): me.calc_normals_split()
    vs = []; ns = []; tris = []
    for lt in me.loop_triangles:
        base = len(vs)
        for li in reversed(lt.loops):
            v = me.vertices[me.loops[li].vertex_index].co; nn = me.corner_normals[li].vector if hasattr(me, "corner_normals") else me.loops[li].normal
            w = ob.matrix_world @ v; nw = (ob.matrix_world.to_3x3() @ nn).normalized()
            vs.append((w.x, w.z, w.y)); ns.append((nw.x, nw.z, nw.y))
        tris += [base, base + 1, base + 2]
    with open(arq, "wb") as fh:
        fh.write(struct.pack("<ii", len(vs), len(tris)))
        for v in vs: fh.write(struct.pack("<3f", *v))
        for n in ns: fh.write(struct.pack("<3f", *n))
        fh.write(struct.pack("<%di" % len(tris), *tris))
    ob.evaluated_get(dg).to_mesh_clear()

indice = []
for esc in PLANO["escadas"]:
    eid = esc["id"]; base = esc["base"]; larg = esc["largura"]; p = esc["piso"]; segs = esc["segmentos"]
    col = bpy.data.collections.new(f"Escada_{eid}"); bpy.context.scene.collection.children.link(col)
    bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children[col.name]
    bm_alv = bmesh.new(); bm_piso = bmesh.new()
    corr = []    # pontos (Blender) do corrimão no lado aberto
    postes = []
    for k, s in enumerate(segs):
        a = (s["ax"], s["ay"], s["az"]); d = (s["dx"], s["dz"]); f = (s["fx"], s["fz"])
        A = Vector((a[0], a[2])); D = Vector((d[0], d[1])); F = Vector((f[0], f[1]))
        fora = F * (larg * 0.5 - 0.035)
        if s["lance"]:
            n, e = s["degraus"], s["espelho"]
            perfil_lance(bm_alv, a, d, f, base, n, e, p, larg)
            for i in range(n):   # piso de concreto com bico de 2,5 cm
                yt = a[1] + (i + 1) * e
                c = A + D * ((i + 0.5) * p - 0.0125)
                caixa_bm(bm_piso, c, D, F, (p + 0.025) * 0.5, larg * 0.5 + 0.01, yt - 0.03, yt + 0.006)
            # guarda-corpo acompanha a linha dos bicos, 0,92 m acima
            for s_ in (0.12, n * p - 0.05):
                q = A + D * s_ + fora; y = a[1] + e * (min(n, s_ / p + 1)) + 0.92
                corr.append(U2B(q.x, y, q.y))
            m = max(1, round(n * p / 0.9))
            for j in range(m + 1):
                s_ = 0.12 + (n * p - 0.17) * j / m; q = A + D * s_ + fora
                y0 = a[1] + e * min(n, math.floor(s_ / p) + 1)
                postes.append((q, y0))
        else:
            comp = s["comp"]; y = a[1]
            c = A + D * (comp * 0.5)
            caixa_bm(bm_alv, c, D, F, comp * 0.5, larg * 0.5, base - 0.05, y - 0.03)
            caixa_bm(bm_piso, c, D, F, comp * 0.5 + 0.01, larg * 0.5 + 0.01, y - 0.03, y + 0.006)
            ultimo = k == len(segs) - 1
            for s_ in (0.05, comp - 0.035):
                q = A + D * s_ + fora; corr.append(U2B(q.x, y + 0.92, q.y)); postes.append((q, y + 0.006))
            if ultimo:   # fecha o fim do patamar de topo; o lado da laje (parede) fica aberto para sair
                q2 = A + D * (comp - 0.035) - F * (larg * 0.5 - 0.1); corr.append(U2B(q2.x, y + 0.92, q2.y)); postes.append((q2, y + 0.006))
    alv = objeto(f"alvenaria_{eid}", bm_alv, M_ALV, bevel=0.008)
    piso = objeto(f"piso_{eid}", bm_piso, M_PISO, bevel=0.004)
    topo = tubo(f"corrimao_{eid}", [tuple(v) for v in corr], 0.022, M_FERRO)
    meio = tubo(f"travessa_{eid}", [tuple(v - Vector((0, 0, 0.46))) for v in corr], 0.014, M_FERRO)
    bmp = bmesh.new()
    for q, y0 in postes:
        r = bmesh.ops.create_cone(bmp, cap_ends=True, segments=10, radius1=0.018, radius2=0.018, depth=0.92)
        for v in r["verts"]: v.co += U2B(q.x, y0 + 0.46, q.y)
    post = objeto(f"colunas_{eid}", bmp, M_FERRO)
    # junta o ferro num objeto
    bpy.ops.object.select_all(action='DESELECT')
    for o in (topo, meio, post): o.select_set(True)
    bpy.context.view_layer.objects.active = post
    with bpy.context.temp_override(object=post, active_object=post, selected_objects=[topo, meio, post], selected_editable_objects=[topo, meio, post]):
        bpy.ops.object.join()
    ferro = post; ferro.name = f"ferro_{eid}"
    for ob, nome in ((alv, "alvenaria"), (piso, "piso"), (ferro, "ferro")):
        gravar(ob, os.path.join(SAIDA, f"escada_{eid}_{nome}.bytes"))
    indice.append(dict(id=eid, arquivos=[f"escada_{eid}_{n}.bytes" for n in ("alvenaria", "piso", "ferro")]))
json.dump(dict(escadas=indice), open(os.path.join(SAIDA, "indice.json"), "w"), indent=1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SAIDA, "escadas_laje.blend"))
print("ESCADAS_BLENDER", len(indice))
