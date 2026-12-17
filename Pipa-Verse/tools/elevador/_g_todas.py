TORRES = ["T1", "T2", "T4", "T5", "T6", "T7", "T8", "T9", "T10", "T11", "T12"]
# Entrada + recepção + elevador nas torres do Centro (09/10/2026) — mesmo projeto da T3 APROVADA (gerar_elevador_t3_APROVADA.py),
# generalizado: tudo é montado no referencial da FACE da entrada (u = ao longo da face, w = para fora, 0 = na face) e no
# referencial da PORTA da casa de máquinas no topo; as peças da torre que mudam ganham cópias "_elev" e as originais somem.
# Modelos do Eduardo intactos: elevador (Elevator_t3.blend + texturas Elevator_t3_tex), sofá e balcão (GLB).
# Uso: TORRES = ["T1", ...] (ou todas menos T3/T8) e rodar pela fila do Blender (tools/elevador/bl.sh).
import bpy, bmesh, math, sys, json
from mathutils import Vector, Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/fachadas")
import importlib, fachadas_lib as L; importlib.reload(L)
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import botoeira_lib as BT; importlib.reload(BT)
U_BOT, Z_BOT = -(1.37 / 2 + 0.30), 1.10      # botoeira de chamada: à direita de quem olha a porta, a 1,10 m do piso

ASSETS = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/"
FACES = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/faces.json"))
# torre redonda T8: centro (449,26; 369,965), raio 9,96, telhado 73,65; tambor da cúpula com raio ≈ 5,67
ESPECIAL = {"T8": {"LW": 8.0, "vest": 1.0, "tirar_faixa": (448.06, 450.46, 378.7), "cupula": {"centro": (449.26, 369.965, 0.0), "raio": 5.6, "z": 73.65, "ang": 180.0}}}
TORRES = globals().get("TORRES") or ["T1", "T2", "T4", "T5", "T6", "T7", "T9", "T10", "T11", "T12"]

# medidas da T3 aprovada
CHAO, H_LOBBY = 0.15, 3.9
LARG_LOBBY, PROF_LOBBY = 10.7, 12.0          # vão da entrada e profundidade da recepção
FRENTE_PORTA = 1.056
VAO, H_VAO = 1.37, 2.375                     # passagem da cabine do elevador do Eduardo (as folhas fechadas cobrem ±0,89)
GIRO = {"N": 0.0, "O": 90.0, "S": 180.0, "L": -90.0}  # giro que leva +Y (frente) para a normal da face

m_piso = L.mat("Elev_Piso_Porcelanato", "#d9d4cb", 0.18)
m_parede = L.mat("Elev_Parede", "#f3efe7", 0.6, 0.0)
m_tinta = L.mat("Elev_ACM_Tinta", "#26253a", 0.16, 0.25)
m_laranja = L.mat("Elev_ACM_Laranja", "#ff9d45", 0.16, 0.25)
m_aro = L.mat("MAT_Loja_Aluminio", "#b9bec4", 0.3, 0.9)
m_vidro = L.mat_vidro()
m_luz = L.mat_luz("Elev_Luz", "#fff3dc", 8.0)

TEX_ELEV = ASSETS + "Elevator_t3_tex/elevator_Material_"
def mat_elevador():
    m = bpy.data.materials.get("Elevator_t3_Material")
    if m: return m
    m = bpy.data.materials.new("Elevator_t3_Material"); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; Lk = nt.links; bsdf = N.get("Principled BSDF")
    def img(nome, cor=True, x=-900, y=0):
        n = N.new("ShaderNodeTexImage"); n.location = (x, y)
        n.image = bpy.data.images.load(TEX_ELEV + nome + ".png", check_existing=True)
        n.image.colorspace_settings.name = "sRGB" if cor else "Non-Color"; return n
    alb = img("Albedo", True, -900, 400); ao = img("AO", False, -900, 150)
    mix = N.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs["Factor"].default_value = 1.0
    Lk.new(alb.outputs["Color"], mix.inputs[6]); Lk.new(ao.outputs["Color"], mix.inputs[7]); Lk.new(mix.outputs[2], bsdf.inputs["Base Color"])
    met = img("Metallic", False, -900, -150); sep = N.new("ShaderNodeSeparateColor")
    Lk.new(met.outputs["Color"], sep.inputs["Color"]); Lk.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
    inv = N.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
    Lk.new(met.outputs["Alpha"], inv.inputs[1]); Lk.new(inv.outputs[0], bsdf.inputs["Roughness"])
    nor = img("Normal", False, -900, -450); nm = N.new("ShaderNodeNormalMap")
    Lk.new(nor.outputs["Color"], nm.inputs["Color"]); Lk.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    emi = img("Emissive", True, -900, -750); Lk.new(emi.outputs["Color"], bsdf.inputs["Emission Color"]); bsdf.inputs["Emission Strength"].default_value = 1.0
    return m

# ------------------------------------------------------------------ utilidades
def bb_mundo(objs):
    vs = [o.matrix_world @ Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    return Vector([min(v[i] for v in vs) for i in range(3)]), Vector([max(v[i] for v in vs) for i in range(3)])

def caixa_mundo(M, a, b):
    """Caixa local (a, b) no referencial M → caixa alinhada no mundo (giros de 90°)."""
    cs = [M @ Vector((x, y, z)) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])]
    return Vector([min(c[i] for c in cs) for i in range(3)]), Vector([max(c[i] for c in cs) for i in range(3)])

def furar(o, a, b):
    """Booleano exato: tira de 'o' a caixa a–b (mundo) e apaga as faces novas que ficaram dentro do vão (igual à T3)."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector(((a[0] + b[0]) / 2 + v.co.x * (b[0] - a[0]), (a[1] + b[1]) / 2 + v.co.y * (b[1] - a[1]), (a[2] + b[2]) / 2 + v.co.z * (b[2] - a[2])))
    me = bpy.data.meshes.new("_corte"); bm.to_mesh(me); bm.free()
    corte = bpy.data.objects.new("_corte", me); bpy.context.scene.collection.objects.link(corte)
    mod = o.modifiers.new("furo", 'BOOLEAN'); mod.operation = 'DIFFERENCE'; mod.object = corte; mod.solver = 'EXACT'
    dg = bpy.context.evaluated_depsgraph_get(); novo = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    o.modifiers.remove(mod); old = o.data; o.data = novo
    if old.users == 0: bpy.data.meshes.remove(old)
    bpy.data.objects.remove(corte, do_unlink=True); bpy.data.meshes.remove(me)
    M = o.matrix_world; e = 0.03
    bm = bmesh.new(); bm.from_mesh(o.data)
    def dentro(f):
        c = M @ f.calc_center_median()
        if not all(a[i] - e <= c[i] <= b[i] + e for i in range(3)): return False
        # faces criadas pelo corte: estritamente dentro em x/y, ou acima do fundo do corte
        return (a[0] + e < c[0] < b[0] - e and a[1] + e < c[1] < b[1] - e) or c[2] > a[2] + e
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if dentro(f)], context='FACES'); bm.to_mesh(o.data); bm.free()

def cortar_caixa(o, a, b):
    """Para malhas ABERTAS (as Janelas da fachada não são sólidos, o booleano não as corta): divide as faces nos 6 planos da
    caixa a–b (mundo) e apaga as que ficam dentro."""
    M = o.matrix_world; Mi = M.inverted(); N3 = M.to_3x3().inverted().transposed()
    bm = bmesh.new(); bm.from_mesh(o.data)
    for eixo in range(3):
        for val, sinal in ((a[eixo], 1), (b[eixo], -1)):
            n = Vector((0, 0, 0)); n[eixo] = 1.0
            co = Vector((0, 0, 0)); co[eixo] = val
            geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
            bmesh.ops.bisect_plane(bm, geom=geom, plane_co=Mi @ co, plane_no=(N3 @ n).normalized())
    e = 0.005
    tirar = [f for f in bm.faces if all(a[i] - e <= (M @ f.calc_center_median())[i] <= b[i] + e for i in range(3))]
    bmesh.ops.delete(bm, geom=tirar, context='FACES'); bm.to_mesh(o.data); bm.free()
    return len(tirar)

def apagar_faces(o, teste):
    M = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
    tirar = [f for f in bm.faces if teste(M @ f.calc_center_median(), [M @ v.co for v in f.verts])]
    bmesh.ops.delete(bm, geom=tirar, context='FACES'); bm.to_mesh(o.data); bm.free()
    return len(tirar)

def copia(o):
    for v in [x for x in bpy.data.objects if x.name == o.name + "_elev"]: bpy.data.objects.remove(v, do_unlink=True)
    c = o.copy(); c.data = o.data.copy(); c.name = o.name + "_elev"
    for cl in o.users_collection: cl.objects.link(c)
    o.hide_set(True); o.hide_render = True
    return c

# ------------------------------------------------------------------ uma torre
def montar(T):
    info = FACES[T]; face = info["escolha"]
    pecas = [o for o in bpy.data.objects if o.get("torre") == T and not o.name.endswith("_elev")]
    def peca(pref): return [o for o in pecas if o.name.startswith(pref) and o.type == 'MESH']
    torre = [o for o in pecas if o.name.startswith("Torre_")][0]
    esp_ = ESPECIAL.get(T, {})
    corpo = peca("Corpo")[0]; cmaqs = peca("CasaMaquinas"); cmaq = cmaqs[0] if cmaqs else None
    for o in peca("EscadaMao"): o.hide_set(True); o.hide_render = True
    m_cinza = cmaq.data.materials[0] if cmaq else next(m for m in corpo.data.materials if m and m.name.startswith("Parede"))
    marqs = peca("Marquise"); m_concreto = next((m for o in marqs + [corpo] for m in o.data.materials if m and m.name.startswith("Concreto")), m_cinza)

    col = L.colecao(f"Elevador_{T}"); L.limpar_colecao(col)
    for o in [x for x in bpy.data.objects if x.name.endswith("_elev") and x.get("torre") == T]: bpy.data.objects.remove(o, do_unlink=True)
    for o in pecas: o.hide_set(False); o.hide_render = False
    for o in peca("EscadaMao"): o.hide_set(True); o.hide_render = True

    # referencial da face da entrada
    x0, y0, x1, y1 = info["corpo"]
    P0 = {"N": ((x0 + x1) / 2, y1), "S": ((x0 + x1) / 2, y0), "L": (x1, (y0 + y1) / 2), "O": (x0, (y0 + y1) / 2)}[face]
    raiz = L.vazio(f"Elevador_{T}", col, None, (P0[0], P0[1], 0.0)); raiz.rotation_euler = (0, 0, math.radians(GIRO[face]))
    bpy.context.view_layer.update(); M = raiz.matrix_world.copy(); Mi = M.inverted()
    comp_face = (x1 - x0) if face in "NS" else (y1 - y0); prof_torre = (y1 - y0) if face in "NS" else (x1 - x0)
    LW = esp_.get("LW", min(LARG_LOBBY, comp_face - 4.0)); PD = min(PROF_LOBBY, prof_torre - 4.5)
    VEST = esp_.get("vest", 0.0)                 # frente de vidro avançada (volume de entrada saliente, torre redonda)
    X0, X1, YN, YF = -LW / 2, LW / 2, VEST, -PD + VEST
    YCAB = YF - 0.2 - 0.01 - FRENTE_PORTA      # frente das portas logo atrás da parede (elas correm por trás dela)

    def cx(n, a0, a1, b0, b1, c0, c1, m, pai=None, bev=0.0):
        return L.caixa_bevel(f"{T}_{n}", col, pai or raiz, (a1 - a0, b1 - b0, c1 - c0), ((a0 + a1) / 2, (b0 + b1) / 2, (c0 + c1) / 2), m, bevel=bev, seg=1)
    def area(n, loc, sx, sy, energia, pai=None):
        ld = bpy.data.lights.get(f"{T}_{n}") or bpy.data.lights.new(f"{T}_{n}", 'AREA')
        ld.shape = 'RECTANGLE'; ld.size = sx; ld.size_y = sy; ld.energy = energia; ld.color = (1.0, 0.95, 0.86)
        lo = bpy.data.objects.new(f"{T}_{n}", ld); col.objects.link(lo); lo.parent = pai or raiz; lo.location = loc
    def marco(n, loc, pai=None):
        o = L.vazio(f"{T}_{n}", col, pai or raiz, loc); o.empty_display_type = 'ARROWS'; o.empty_display_size = 0.5

    # ---- cópias alteradas das peças da torre
    a, b = caixa_mundo(M, (X0, YF - 0.05, CHAO - 0.05), (X1, YN + 0.6, CHAO + H_LOBBY + 0.1))
    ce = copia(corpo); furar(ce, a, b)
    if esp_.get("tirar_faixa"):
        # 09/10 (Eduardo: "não quero esse detalhe nessa torre"): sai a faixa de pedra lisa da antiga escada (caixa colada na
        # fachada norte); atrás dela a parede bege e as faixas de vidro/verdes da torre continuam inteiras
        x0f, x1f, y0f = esp_["tirar_faixa"]
        nf = apagar_faces(ce, lambda p, vs: all(x0f - 0.02 <= v.x <= x1f + 0.02 and v.y >= y0f - 0.02 for v in vs) and
                          ce.material_slots[0] is not None and True)
        print(T, "faixa de pedra tirada:", nf, "faces")
        cc_ = Vector(esp_["cupula"]["centro"]); dgp = bpy.context.evaluated_depsgraph_get()
        okp, locp, nnp, ip, obp, _ = bpy.context.scene.ray_cast(dgp, Vector((cc_.x + 9.17 * math.cos(math.radians(60)), cc_.y + 9.17 * math.sin(math.radians(60)), 120)), Vector((0, 0, -1)))
        m_par = obp.material_slots[obp.data.polygons[ip].material_index].material if okp else m_cinza
        r0_, r1_, za_, zb_ = 9.035, 9.305, 73.64, 74.65
        bm = bmesh.new(); anel = []
        for k in range(13):
            a_ = math.radians(80 + 20 * k / 12)
            anel.append([bm.verts.new((cc_.x + r * math.cos(a_), cc_.y + r * math.sin(a_), z)) for r, z in ((r0_, za_), (r1_, za_), (r1_, zb_), (r0_, zb_))])
        for k in range(12):
            a_, b_ = anel[k], anel[k + 1]
            for i in range(4): bm.faces.new((a_[i], a_[(i + 1) % 4], b_[(i + 1) % 4], b_[i]))
        bm.faces.new(anel[0][::-1]); bm.faces.new(anel[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(f"{T}_Parapeito_Arco"); bm.to_mesh(me); bm.free(); me.materials.append(m_par)
        uvl = me.uv_layers.new()
        for f_ in me.polygons:
            n_ = f_.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
            for li in f_.loop_indices:
                v_ = me.vertices[me.loops[li].vertex_index].co
                uvl.data[li].uv = ((v_.x / 3, v_.y / 3) if aa[2] > 0.7 else (math.atan2(v_.y - cc_.y, v_.x - cc_.x) * 9.17 / 3, v_.z / 3))
        pa = bpy.data.objects.new(f"{T}_Parapeito_Arco", me); col.objects.link(pa)
        print(T, "parapeito refeito em arco, material", m_par.name if m_par else None)
    a2, b2 = caixa_mundo(M, (X0, YCAB - 1.45, CHAO - 0.1), (X1, YN + 0.6, CHAO + H_LOBBY + 0.1))
    cmaq_bb = bb_mundo([cmaq]) if cmaq else (Vector((0, 0, -999)), Vector((0, 0, -998)))   # T8: sem casa de máquinas
    topo_a, topo_b = cmaq_bb[0] + Vector((0.2, 0.2, -0.1)), Vector((cmaq_bb[1].x - 0.2, cmaq_bb[1].y - 0.2, cmaq_bb[0].z + 0.35))
    for o in peca("Montantes"):
        c = copia(o); furar(c, a2, b2); furar(c, topo_a, topo_b)
    for o in peca("Janelas"):   # malha aberta: corte por planos
        c = copia(o); n1 = cortar_caixa(c, a2, b2); n2 = cortar_caixa(c, topo_a, topo_b)
        print(T, "janelas: faces tiradas na entrada", n1, "| no topo", n2)
    for o in peca("Terreo_lojas"):
        c = copia(o)
        apagar_faces(c, lambda p, vs: X0 - 0.02 <= (Mi @ p).x <= X1 + 0.02 and (Mi @ p).y > YN - 0.3 and p.z < 4.0)
    # faixa lisa atrás da antiga escada (sobe a torre inteira) e recorte que a escada fazia na marquise
    esc = peca("EscadaMao")[0]; ea, eb = bb_mundo([esc]); ec = (ea + eb) / 2
    for o in marqs:
        c = copia(o); apagar_faces(c, lambda p, vs: (max(v.z for v in vs) - min(v.z for v in vs)) > 20)
    fesc = info["face_escada"]
    nrm = {"N": Vector((0, 1, 0)), "S": Vector((0, -1, 0)), "L": Vector((1, 0, 0)), "O": Vector((-1, 0, 0))}[fesc]
    tan = Vector((-nrm.y, nrm.x, 0))
    pf = {"N": y1, "S": y0, "L": x1, "O": x0}[fesc]
    dg = bpy.context.evaluated_depsgraph_get()
    def tem_laje(p):
        ok, loc, n, i, ob, _ = bpy.context.scene.ray_cast(dg, Vector((p.x, p.y, 4.6)), Vector((0, 0, -1)))
        return ok and 4.0 < loc.z < 4.5
    meio_lado = Vector((ec.x, ec.y, 0)) + nrm * 0.75
    if not tem_laje(meio_lado) and tem_laje(meio_lado + tan * 1.4) and tem_laje(meio_lado - tan * 1.4):
        ctr = Vector((ec.x, ec.y, 0)); g0 = ctr - tan * 0.8; g1 = ctr + tan * 0.8
        if fesc in "NS": xs = sorted((g0.x, g1.x)); ys = sorted((pf, pf + nrm.y * 1.5))
        else: xs = sorted((pf, pf + nrm.x * 1.5)); ys = sorted((g0.y, g1.y))
        rem = L.caixa_bevel(f"{T}_Marquise_Remendo", col, None, (xs[1] - xs[0], ys[1] - ys[0], 0.25), ((xs[0] + xs[1]) / 2, (ys[0] + ys[1]) / 2, 4.225), m_concreto, bevel=0.0, seg=1)
        ORIG = torre.matrix_world.translation; me = rem.data; uv = me.uv_layers.active or me.uv_layers.new(); Mr = rem.matrix_world
        for f in me.polygons:
            n_ = Mr.to_3x3() @ f.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
            for li in f.loop_indices:
                v = Mr @ me.vertices[me.loops[li].vertex_index].co - ORIG
                q = (v.x, v.y) if aa[2] >= max(aa[0], aa[1]) else (v.x, v.z) if aa[1] >= aa[0] else (v.y, v.z)
                uv.data[li].uv = (q[0] / 3.0, q[1] / 3.0)
        print(T, "marquise remendada na face", fesc)
    else:
        print(T, "marquise: sem recorte da escada para remendar (ou sem laje) na face", fesc)

    if VEST > 0:
        prof_in = -1.4                           # até onde as laterais entram na parede curva
        for nome_, u0, u1 in (("Vest_Lado_Esq", X0 - 0.3, X0), ("Vest_Lado_Dir", X1, X1 + 0.3)):
            o_ = cx(nome_, u0, u1, prof_in, YN + 0.05, CHAO, CHAO + H_LOBBY + 0.2, m_concreto)
        cx("Vest_Laje", X0 - 0.3, X1 + 0.3, prof_in, YN + 0.5, CHAO + H_LOBBY, 4.35, m_concreto)
        ORIGT = torre.matrix_world.translation
        for o_ in [x for x in col.objects if x.name.startswith(f"{T}_Vest_")]:
            me_ = o_.data; uv_ = me_.uv_layers.active or me_.uv_layers.new(); Mo = o_.matrix_world
            for f_ in me_.polygons:
                n_ = Mo.to_3x3() @ f_.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
                for li in f_.loop_indices:
                    v_ = Mo @ me_.vertices[me_.loops[li].vertex_index].co - ORIGT
                    q = (v_.x, v_.y) if aa[2] >= max(aa[0], aa[1]) else (v_.x, v_.z) if aa[1] >= aa[0] else (v_.y, v_.z)
                    uv_.data[li].uv = (q[0] / 3.0, q[1] / 3.0)

    # ---- entrada (vitrine igual às lojas) e letreiro
    base = L.vazio(f"{T}_Entrada", col, raiz, (0, 0, CHAO))
    L.vitrine(f"{T}_Vitrine", col, base, X0, X1, YN - 0.16, 0.2, 3.6, m_aro, m_vidro, m_piso, m_parede, m_parede, m_luz, porta=2.0, modulo=1.35, lados=False, interior=False)
    dl = VEST - 0.9 if VEST > 0 else 0.0     # torre com volume de entrada: letreiro na frente da laje do volume
    cx("Letreiro_Base", -2.6, 2.6, 0.9 + dl, 1.4 + dl, 4.35, 4.45, m_laranja)
    let = L.vazio(f"{T}_Letreiro_Giro", col, raiz, (0, 1.22 + dl, 4.82)); let.rotation_euler = (0, 0, math.pi)
    L.palavra(f"{T}_Letreiro", col, let, "TORRE " + T, "LilitaOne-Regular", 0.62, 0.1, (0, 0, 0), m_parede, m_tinta, contorno=0.035)

    # ---- recepção
    cx("Piso", X0, X1, YF, YN - 0.05, CHAO, CHAO + 0.02, m_piso)
    cx("Forro", X0, X1, YF, YN - 0.05, CHAO + H_LOBBY, CHAO + H_LOBBY + 0.12, m_parede)
    cx("Parede_Esq", X0, X0 + 0.12, YF, YN - 0.05, CHAO, CHAO + H_LOBBY, m_parede)
    cx("Parede_Dir", X1 - 0.12, X1, YF, YN - 0.05, CHAO, CHAO + H_LOBBY, m_parede)
    d0, d1 = -VAO / 2, VAO / 2; HP = CHAO + H_VAO
    cx("Fundo_Esq", X0, d0, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
    cx("Fundo_Dir", d1, X1, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
    cx("Fundo_Cima", d0, d1, YF - 0.2, YF, HP, CHAO + H_LOBBY, m_parede)
    cx("Placa_Fundo", -3.9, -2.6, YF, YF + 0.02, CHAO + 1.6, CHAO + 2.1, m_tinta)
    L.texto(f"{T}_Placa_Texto", col, raiz, "TORRE " + T, "LilitaOne-Regular", 0.2, 0.01, (-3.25, YF + 0.025, CHAO + 1.85), m_parede, bevel=0.0, rot=(0, 0, math.pi))
    for k, w in enumerate((YF + PD * 0.25, YF + PD * 0.54, YF + PD * 0.83)):
        cx(f"Luz_Forro_{k}", X0 + 1.0, X1 - 1.0, w - 0.1, w + 0.1, CHAO + H_LOBBY - 0.02, CHAO + H_LOBBY, m_luz)
    area("Luz_Recepcao", (0, YF + PD / 2, CHAO + H_LOBBY - 0.05), LW - 1.0, PD - 2.0, 900.0 * (LW * PD) / (10.7 * 12))
    cx("Tapete", -1.6, 1.6, YN - 3.2, YN - 0.6, CHAO + 0.02, CHAO + 0.03, m_tinta)

    def importar_glb(arq, nome, loc, giro, esc=1.0):
        antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=ASSETS + arq)
        novos = [o for o in bpy.data.objects if o not in antes]
        for o in novos:
            for c in list(o.users_collection): c.objects.unlink(o)
            col.objects.link(o)
        g = L.vazio(f"{T}_{nome}", col, raiz, (0, 0, 0))
        for r in [o for o in novos if o.parent is None]: r.parent = g
        g.scale = (esc,) * 3; g.rotation_euler = (0, 0, math.radians(giro)); bpy.context.view_layer.update()
        vs = [Mi @ (o.matrix_world @ Vector(c)) for o in novos if o.type == 'MESH' for c in o.bound_box]
        c = Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, (min(v.y for v in vs) + max(v.y for v in vs)) / 2, min(v.z for v in vs)))
        g.location = Vector(loc) - c; bpy.context.view_layer.update()
    ym = YF + PD * 0.47
    importar_glb("sofa_t3.glb", "Sofa", (X0 + 0.17 + 1.16, ym, CHAO + 0.02), 90, 0.0254)
    importar_glb("balcao_recepcao_vazado_t3.glb", "Balcao", (X1 - 0.12 - 0.9 - 0.22, ym, CHAO + 0.02), 90)

    # ---- elevador do Eduardo, intacto (só posição/giro) + texturas dele
    def elevador(nome, pai, centro):
        with bpy.data.libraries.load(ASSETS + "Elevator_t3.blend", link=False) as (src, dst):
            dst.objects = list(src.objects)
        objs = [o for o in dst.objects if o is not None]; nomes = {o: o.name for o in objs}
        g = L.vazio(f"{T}_{nome}", col, pai, (0, 0, 0))
        for o in objs: col.objects.link(o)
        bpy.context.view_layer.update()
        cab = [o for o in objs if nomes[o].startswith("Cabin")][0]
        vs = [cab.matrix_world @ v.co for v in cab.data.vertices]
        c = Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, (min(v.y for v in vs) + max(v.y for v in vs)) / 2, min(v.z for v in vs)))
        for o in objs:
            mw = o.matrix_world.copy(); mw.translation -= c
            o.parent = g; o.matrix_parent_inverse.identity(); o.matrix_basis = mw   # relativo ao conjunto (não ao mundo)
            base_ = "Cube.002" if nomes[o].startswith("Cube.002") else nomes[o].split(".")[0]
            o.name = f"{T}_{nome}_{base_}"
            if o.type == 'MESH':
                for sl in o.material_slots: sl.material = mat_elevador()
        g.location = centro; bpy.context.view_layer.update()
        return g
    elevador("Elevador_Terreo", raiz, (0, YCAB, CHAO))
    BT.botoeira(L, col, raiz, f"{T}_Botoeira_Terreo", U_BOT, YF, CHAO + Z_BOT, True)
    cx("Poco_Esq", -1.85, -1.65, YCAB - 1.2, YF - 0.2, CHAO, CHAO + 3.0, m_cinza)
    cx("Poco_Dir", 1.65, 1.85, YCAB - 1.2, YF - 0.2, CHAO, CHAO + 3.0, m_cinza)
    cx("Poco_Fundo", -1.85, 1.85, YCAB - 1.4, YCAB - 1.2, CHAO, CHAO + 3.0, m_cinza)

    # ---- topo da T8 (redonda): o anel do telhado tem só 3,4 m (tambor da cúpula r 5,6 → parapeito r 9,04) — casa de máquinas
    # retangular não cabe; a saída do elevador fica DENTRO do tambor: parede de portal reta na corda (bordas rentes à curva),
    # forro curvo por cima do recuo, cabine dentro do tambor, porta para o anel (lado oeste: 3,4 m livres)
    if esp_.get("cupula"):
        cc = Vector(esp_["cupula"]["centro"]); R = esp_["cupula"]["raio"]; z0 = esp_["cupula"]["z"]; ang = math.radians(esp_["cupula"]["ang"])
        d = Vector((math.cos(ang), math.sin(ang), 0)); MEIA = 1.8; HP_ = 3.0; e = 0.2
        rc = math.sqrt(R * R - MEIA * MEIA)               # corda: as bordas da parede encostam no tambor
        p_front = cc + d * rc; p_front.z = z0
        rcm = L.vazio(f"Elevador_{T}_Topo", col, None, tuple(p_front)); rcm.rotation_euler = (0, 0, math.atan2(d.y, d.x) - math.pi / 2)
        bpy.context.view_layer.update(); Mc = rcm.matrix_world.copy()
        cor = peca("Coroamento")[0]; m_tambor = next((m for m in cor.data.materials if m and m.name.startswith("Parede")), m_cinza)
        ccor = copia(cor)
        aa, bb = caixa_mundo(Mc, (-MEIA, -0.6, -0.1), (MEIA, R - rc + 0.3, HP_))
        print(T, "tambor: faces tiradas no portal", cortar_caixa(ccor, aa, bb))
        cx("Portal_Esq", -MEIA, -VAO / 2, -e, 0, 0, HP_, m_tambor, pai=rcm)
        cx("Portal_Dir", VAO / 2, MEIA, -e, 0, 0, HP_, m_tambor, pai=rcm)
        cx("Portal_Cima", -VAO / 2, VAO / 2, -e, 0, H_VAO, HP_, m_tambor, pai=rcm)
        # forro do recuo: segmento entre a corda e o arco do tambor, na altura do topo do portal
        bm = bmesh.new(); pts = []
        for k in range(17):
            u = -MEIA + 2 * MEIA * k / 16
            pts.append((u, math.sqrt(max(0.0, R * R - u * u)) - rc))
        vs = [bm.verts.new((u, w, HP_)) for u, w in pts]
        f = bm.faces.new(vs); f.normal_update()
        ext = bmesh.ops.extrude_face_region(bm, geom=[f])
        for v in [x for x in ext["geom"] if isinstance(x, bmesh.types.BMVert)]: v.co.z += 0.12
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(f"{T}_Portal_Forro"); bm.to_mesh(me); bm.free()
        fo = bpy.data.objects.new(f"{T}_Portal_Forro", me); col.objects.link(fo); fo.parent = rcm; me.materials.append(m_tambor)
        e = 0.2
        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
        BT.botoeira(L, col, rcm, f"{T}_Botoeira_Topo", U_BOT, 0.0, Z_BOT, False)
        fcm = "oeste, dentro do tambor da cúpula"
    else:
        # ---- topo: casa de máquinas oca, porta para o meio do telhado
        ca, cb = cmaq_bb; zc0, zc1 = ca.z, cb.z
        centro_teto = Vector(((x0 + x1) / 2, (y0 + y1) / 2))
        faces_cm = {"N": (Vector((0, 1)), (ca.x + cb.x) / 2, cb.y), "S": (Vector((0, -1)), (ca.x + cb.x) / 2, ca.y),
                    "L": (Vector((1, 0)), cb.x, (ca.y + cb.y) / 2), "O": (Vector((-1, 0)), ca.x, (ca.y + cb.y) / 2)}
        def folga(f):
            n_, px, py = faces_cm[f]
            borda = {"N": y1 - py, "S": py - y0, "L": x1 - px, "O": px - x0}[f]
            return borda
        cand = [f for f in faces_cm if folga(f) >= 2.5] or list(faces_cm)
        fcm = esp_.get("cm_face") or max(cand, key=lambda f: faces_cm[f][0].dot((centro_teto - Vector((faces_cm[f][1], faces_cm[f][2]))).normalized()))
        n_, px, py = faces_cm[fcm]
        rcm = L.vazio(f"Elevador_{T}_Topo", col, None, (px, py, zc0)); rcm.rotation_euler = (0, 0, math.radians(GIRO[fcm]))
        bpy.context.view_layer.update(); Mc = rcm.matrix_world.copy(); Mci = Mc.inverted()
        la, lb = Mci @ ca, Mci @ cb
        U0, U1 = min(la.x, lb.x), max(la.x, lb.x); W0 = min(la.y, lb.y)      # W1 = 0 (face da porta)
        H = zc1 - zc0; e = 0.2
        if cmaq: cmaq.hide_set(True); cmaq.hide_render = True
        cx("CM_Parede_Esq", U0, U0 + e, W0, 0, 0, H, m_cinza, pai=rcm)
        cx("CM_Parede_Dir", U1 - e, U1, W0, 0, 0, H, m_cinza, pai=rcm)
        cx("CM_Parede_Fundo", U0, U1, W0, W0 + e, 0, H, m_cinza, pai=rcm)
        cx("CM_Laje", U0, U1, W0, 0, H, H + 0.15, m_concreto, pai=rcm)
        cx("CM_Frente_Esq", U0, -VAO / 2, -e, 0, 0, H, m_cinza, pai=rcm)
        cx("CM_Frente_Dir", VAO / 2, U1, -e, 0, 0, H, m_cinza, pai=rcm)
        cx("CM_Frente_Cima", -VAO / 2, VAO / 2, -e, 0, H_VAO, H, m_cinza, pai=rcm)
        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
        BT.botoeira(L, col, rcm, f"{T}_Botoeira_Topo", U_BOT, 0.0, Z_BOT, False)
        cx("CM_Parede_Interna", U0, U1, YCT - 1.17, YCT - 0.97, 0, H, m_cinza, pai=rcm)

    # ---- âncoras do jogo
    marco("Chamar_Terreo", (0, YF + 1.2, CHAO)); marco("Cabine_Terreo_Centro", (0, YCAB, CHAO)); marco("Entrada_Rua", (0, YN + 2.5, CHAO))
    marco("Chamar_Topo", (0, 1.2, 0), rcm); marco("Cabine_Topo_Centro", (0, YCT, 0), rcm)
    bpy.context.view_layer.update()
    print(T, "entrada na face", face, f"(recepção {LW:.1f} × {PD:.1f}) | topo: porta da casa de máquinas para", fcm, "| peças", len(col.all_objects))

for T in TORRES:
    montar(T)
