# Tarefa 9 (06/10/2026): toalha (capa) de barbeiro como TECIDO simulado no Blender, sobre o avatar sentado
# (ação barbearia_sentado). Capa infantil retangular com a gola recortada na forma medida do pescoço, presa ao osso Neck; o resto cai só pela física (Cloth),
# colidindo com a malha do corpo (Default) e com a malha real da cadeira. Nada do pano é posicionado à mão.
# Forma inicial: cone que nasce ACIMA de tudo (corpo e cadeira) para não começar atravessado; a simulação começa no
# quadro -80 (pose do quadro 0 parada) para a toalha já estar assentada no quadro 0. Gera o objeto "Toalha" e assa o cache.
import bpy, bmesh, math
from mathutils import Vector, Matrix
import time as _time
_T0 = _time.time()
def _log(msg):
    with open("D:/Pipa Verse/Pipa-Verse/tools/animacao/toalha_log.txt", "a", encoding="utf-8") as _f:
        _f.write("%6.1f s  %s" % (_time.time() - _T0, msg) + chr(10))
_log("início")
sc = bpy.context.scene
G = bpy.data.objects["Genies"]
# 06/10: a cena do Blender não começa antes do 0 (o tecido reiniciava no quadro 0). A ação entra como faixa no NLA a partir
# do quadro 80, com a pose do quadro 0 parada antes: 0-80 = a toalha assenta, 80-199 = o ciclo dos pés balançando.
OFF = 80
G.animation_data.action = None
for t in list(G.animation_data.nla_tracks):
    if t.name == "barbearia": G.animation_data.nla_tracks.remove(t)
trilha = G.animation_data.nla_tracks.new(); trilha.name = "barbearia"
faixa = trilha.strips.new("barbearia_sentado", OFF, bpy.data.actions["barbearia_sentado"]); faixa.extrapolation = 'HOLD'; faixa.repeat = 2                                # 2 ciclos: prova que não deriva
CORPO = bpy.data.objects["Default"]
raiz = [o for o in bpy.data.collections["Barbearia"].objects if o.type == "EMPTY" and o.name.startswith("cadeira_barbeiro")][0]
CADEIRA = [o for o in raiz.children_recursive if o.type == 'MESH']
R_IN, GOMOS = 0.075, 72
INICIO, FIM = 0, globals().get("FIM_FASE_A", OFF + 239)   # fase A (assentar) pode parar no 80

_log("apagar toalha velha")
velha = bpy.data.objects.get("Toalha")
if velha:
    me_v = velha.data; bpy.data.objects.remove(velha); bpy.data.meshes.remove(me_v)
sc.frame_set(OFF); bpy.context.view_layer.update()
# 06/10 (2ª reprovação: borda serrilhada, vão no pescoço): a GOLA é uma faixa lisa e justa (como o neoprene das fotos do
# Eduardo), 3 mm fora da pele, medida na malha do pescoço em 72 ângulos e em 5 alturas; a capa sai por baixo dela.
_log("medir pescoço")
nk = G.pose.bones["Neck"]
NB = G.matrix_world @ nk.head; NT = G.matrix_world @ nk.tail
from mathutils.bvhtree import BVHTree
_dg = bpy.context.evaluated_depsgraph_get(); _VS, _FS = [], []
for _o in (CORPO, bpy.data.objects["unified-face"]):                       # o pescoço acima de 2,4 cm está na malha da cabeça
    _m = _o.evaluated_get(_dg).to_mesh(); _b = len(_VS)
    _VS += [_o.matrix_world @ v.co for v in _m.vertices]; _FS += [tuple(_b + i for i in p.vertices) for p in _m.polygons]
    _o.evaluated_get(_dg).to_mesh_clear()
ARV_CORPO = BVHTree.FromPolygons(_VS, _FS)
def eixo_em(z): return NB.lerp(NT, (z - NB.z) / (NT.z - NB.z))         # ponto do eixo do pescoço na altura z
def pele(a, z):                                                            # primeira SAÍDA da malha a partir do eixo
    dr = Vector((math.cos(a), math.sin(a), 0)); o = eixo_em(z); dist = 0.0
    for _ in range(6):
        h = ARV_CORPO.ray_cast(o, dr, 0.2)
        if h[0] is None: return None
        dist += (h[0] - o).length
        if h[1].dot(dr) > 0: return dist
        o = h[0] + dr * 0.0005; dist += 0.0005
    return None
def anel(z): return [pele(2 * math.pi * k / GOMOS, z) for k in range(GOMOS)]
def so_pescoco(rr): return all(r is not None and r < 0.06 for r in rr)    # fatia só de pescoço (abaixo disso é trapézio)
z0 = NB.z                                                                  # base da faixa: 1ª altura que é só pescoço (acima do trapézio)
for _ in range(40):
    if so_pescoco(anel(z0)): break
    z0 += 0.003
ALT = 0.035                                                                # altura da faixa (desce se o queixo atrapalhar)
while ALT > 0.02 and not so_pescoco(anel(z0 + ALT)): ALT -= 0.005
NIV = [ALT * f for f in (0, 0.25, 0.5, 0.75, 1.0)]
RAW = [anel(z0 + h) for h in NIV]
centro = eixo_em(z0 + NIV[1])
_log("gola medida")
print("gola: base %.3f m acima do osso do pescoço, altura %.1f cm, raio da pele %.1f a %.1f cm" % (
    z0 - NB.z, ALT * 100, min(min(r) for r in RAW) * 100, max(max(r) for r in RAW) * 100))

# 06/10 (reprovado o disco de 0,95 m que cobria a cadeira): capa infantil RETANGULAR como nas fotos de referência do
# Eduardo: cobre só a criança, cai reta do pescoço pelo peito, passa dos joelhos e pende; braços e encosto da cadeira à mostra.
# Medidas tiradas do avatar: largura = 2,8 x ombros (cobre os braços apoiados); frente = pescoço→joelho + 0,25 m; costas = 0,40 m.
_log("juntar pontos do relevo")
dg = bpy.context.evaluated_depsgraph_get()
pts = []
GRP = {g.index: g.name for g in CORPO.vertex_groups}
me = CORPO.evaluated_get(dg).to_mesh()
for v, vo in zip(me.vertices, CORPO.data.vertices):
    dono = GRP[max(vo.groups, key=lambda x: x.weight).group] if vo.groups else ""
    if not dono.startswith("Head"): pts.append(CORPO.matrix_world @ v.co)   # base do pescoço/trapézio entram: o pano nasce por cima
CORPO.evaluated_get(dg).to_mesh_clear()
for o in CADEIRA: pts += [o.matrix_world @ v.co for v in o.data.vertices]
_log("pontos juntados")
def PW(b): return G.matrix_world @ G.pose.bones[b].head
FR = (PW("LeftLeg") + PW("RightLeg") - PW("LeftUpLeg") - PW("RightUpLeg")); FR.z = 0; FR.normalize()   # frente = direção das coxas (o eixo do esqueleto estava invertido)
LAT = FR.cross(Vector((0, 0, 1))).normalized()
OMBROS = (PW("LeftArm") - PW("RightArm")).length
JOELHO = ((PW("LeftLeg") + PW("RightLeg")) / 2 - centro).length
LARG, FRENTE, TRAS, PASSO = globals().get("LARG_X", 3.5) * OMBROS, JOELHO + 0.25, 0.40, 0.025   # 06/10 16h: lateral maior (2,8 era curta)
# 06/10: a capa derivava sempre para o lado direito com a gola torta: medidas espelhadas (plano do meio do corpo) e
# suavizadas entre ângulos vizinhos, sem nunca ficar dentro da pele.
_phi = math.atan2(FR.y, FR.x)
def _gomo(a): return int(round((a % (2 * math.pi)) / (2 * math.pi) * GOMOS)) % GOMOS
def _ajeita(rr):
    rr = [max(rr[k], rr[_gomo(2 * _phi - 2 * math.pi * k / GOMOS)]) for k in range(GOMOS)]
    return [max(rr[k], sum(rr[(k + j) % GOMOS] for j in range(-2, 3)) / 5) for k in range(GOMOS)]
ANEIS_GOLA = [_ajeita(r) for r in RAW]
print("capa: ombros %.2f m -> largura %.2f m; frente %.2f m; costas %.2f m" % (OMBROS, LARG, FRENTE, TRAS))
def _prende_no_pescoco(o):
    pbn = G.pose.bones["Neck"]
    o.parent = G; o.parent_type = 'BONE'; o.parent_bone = "Neck"
    o.matrix_parent_inverse = (G.matrix_world @ pbn.matrix @ Matrix.Translation((0, pbn.length, 0))).inverted()
    o.location = centro
_log("faixa da gola")
# ---- faixa da gola (rígida, presa ao pescoço)
for nome in ("Toalha_gola",):
    velho = bpy.data.objects.get(nome)
    if velho:
        md = velho.data; bpy.data.objects.remove(velho); bpy.data.meshes.remove(md)
bmg = bmesh.new(); an_g = []
for h, rr in zip(NIV, ANEIS_GOLA):
    off = eixo_em(z0 + h) - centro
    an_g.append([bmg.verts.new(off + Vector((math.cos(2 * math.pi * k / GOMOS) * (rr[k] + 0.003), math.sin(2 * math.pi * k / GOMOS) * (rr[k] + 0.003), 0)))
                 for k in range(GOMOS)])
for i in range(len(an_g) - 1):
    for k in range(GOMOS):
        bmg.faces.new((an_g[i][k], an_g[i][(k + 1) % GOMOS], an_g[i + 1][(k + 1) % GOMOS], an_g[i + 1][k]))
mg = bpy.data.meshes.new("Toalha_gola"); bmg.to_mesh(mg); bmg.free()
for p in mg.polygons: p.use_smooth = True
gola_ob = bpy.data.objects.new("Toalha_gola", mg); bpy.data.collections["Barbearia"].objects.link(gola_ob)
mat_g = bpy.data.materials.get("Toalha_gola_neoprene") or bpy.data.materials.new("Toalha_gola_neoprene")
mat_g.use_nodes = True; bg = mat_g.node_tree.nodes.get("Principled BSDF")
bg.inputs["Base Color"].default_value = (0.012, 0.012, 0.014, 1); bg.inputs["Roughness"].default_value = 0.8
mg.materials.append(mat_g)
_prende_no_pescoco(gola_ob)
sg = gola_ob.modifiers.new("espessura", 'SOLIDIFY'); sg.thickness = 0.003; sg.offset = 0
lg = gola_ob.modifiers.new("liso", 'SUBSURF'); lg.levels = 2; lg.render_levels = 2
_log("malha da capa")
# ---- capa: malha RADIAL (anéis da gola até a borda do retângulo): borda interna lisa, sem dentes de serra
INTERNO = [ANEIS_GOLA[1][k] + 0.0015 for k in range(GOMOS)]               # o pano entra por baixo da faixa (1,5 mm da pele)
def borda(d):
    a_, b_ = d.dot(LAT), d.dot(FR)
    t1 = (LARG / 2) / abs(a_) if abs(a_) > 1e-6 else 9.0
    t2 = ((FRENTE if b_ > 0 else TRAS) / abs(b_)) if abs(b_) > 1e-6 else 9.0
    return d * min(t1, t2)
# 06/10: com 72 gomos até a gola as arestas perto do pescoço tinham 4 mm (contra 1-3 cm no resto) e o pano "explodia"
# depois do assentamento. Perto da gola 36 gomos (~8 mm); a partir do anel IT, 72 gomos, com uma faixa de transição em triângulos.
# 06/10: com ângulos iguais a FRENTE (lado comprido) ficava com ~4 cm entre vértices na barra e a canela passava entre
# eles, enganchava e arremessava o pano. Agora os pontos da borda são distribuídos por igual ao longo do contorno do
# retângulo (144 = ~2,7 cm) e os anéis seguem esses mesmos ângulos; perto da gola 36 -> 72 -> 144 com transições.
NR = 40; NB_ = 144; IT, IT2 = 3, 10
_cantos = [LAT * (LARG / 2) + FR * FRENTE, LAT * (-LARG / 2) + FR * FRENTE, LAT * (-LARG / 2) - FR * TRAS, LAT * (LARG / 2) - FR * TRAS]
_lados = [(_cantos[j], _cantos[(j + 1) % 4]) for j in range(4)]
_per = sum((b - a).length for a, b in _lados)
def _no_contorno(t):                                                       # ponto a fração t do perímetro
    s_ = t * _per
    for a, b in _lados:
        L_ = (b - a).length
        if s_ <= L_: return a.lerp(b, s_ / L_)
        s_ -= L_
    return _lados[-1][1]
_c0 = math.atan2(_cantos[0].y, _cantos[0].x)
BORDA = [_no_contorno(j / NB_) for j in range(NB_)]
BORDA.sort(key=lambda p: (math.atan2(p.y, p.x) - _c0) % (2 * math.pi))    # ordem angular a partir de um canto
ANG = [math.atan2(p.y, p.x) for p in BORDA]
def r_interno(a):
    x = (a % (2 * math.pi)) / (2 * math.pi) * GOMOS; k = int(x) % GOMOS; t = x - int(x)
    return INTERNO[k] * (1 - t) + INTERNO[(k + 1) % GOMOS] * t
def ponto(i, k, n):
    j = k * (NB_ // n); a = ANG[j]; d = Vector((math.cos(a), math.sin(a), 0))
    return (d * r_interno(a)).lerp(BORDA[j], i / NR)
def n_do_anel(i): return 36 if i < IT else (72 if i < IT2 else NB_)
bm = bmesh.new(); an = []
for i in range(NR + 1):
    n = n_do_anel(i)
    an.append([bm.verts.new(ponto(i, k, n)) for k in range(n)])
for i in range(NR):
    A, B = an[i], an[i + 1]; n = len(A)
    if len(A) == len(B):
        for k in range(n): bm.faces.new((A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]))
    else:                                                                  # transição n -> 2n
        for k in range(n):
            a_, b_ = A[k], A[(k + 1) % n]; c_, d_, e_ = B[2 * k], B[2 * k + 1], B[(2 * k + 2) % len(B)]
            bm.faces.new((a_, d_, c_)); bm.faces.new((a_, b_, e_, d_))
bm.verts.index_update()
ANEL_DE = {}
for i, linha in enumerate(an):
    for k, v in enumerate(linha): ANEL_DE[v.index] = (i, k / len(linha))
uv = bm.loops.layers.uv.new("UVMap")
for f in bm.faces:
    for l in f.loops:
        i, u = ANEL_DE[l.vert.index]; l[uv].uv = (u, i / NR)
_log("malha pronta")
me = bpy.data.meshes.new("Toalha"); bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = True
ob = bpy.data.objects.new("Toalha", me); bpy.data.collections["Barbearia"].objects.link(ob)
ob.location = centro
mat = bpy.data.materials.get("Toalha_tecido") or bpy.data.materials.new("Toalha_tecido")
mat.use_nodes = True; bsdf = mat.node_tree.nodes.get("Principled BSDF")
bsdf.inputs["Base Color"].default_value = (0.02, 0.02, 0.025, 1); bsdf.inputs["Roughness"].default_value = 0.55
me.materials.append(mat)
# presos: os 2 primeiros anéis (escondidos sob a faixa da gola)
gola = ob.vertex_groups.new(name="gola")
PRESOS = [vi for vi, (i, u) in ANEL_DE.items() if i <= 1]
gola.add(PRESOS, 1.0, 'REPLACE'); PRESOS = set(PRESOS)
_log("casca antiga")
# 06/10: o disco plano atravessava ombros e encosto. Posição INICIAL = casca 2 cm acima de tudo que está embaixo de cada
# ponto (raio horizontal de 4 cm); forma de REPOUSO do tecido = o disco plano (chave "plano"), então ele cai pela física.
plano = [v.co.copy() for v in me.vertices]
grade = {}
for p in pts:
    d = p - centro; grade.setdefault((int(math.floor(d.x / 0.04)), int(math.floor(d.y / 0.04))), []).append(d)
for v in me.vertices:
    x, y = v.co.x, v.co.y; r = math.hypot(x, y)
    if v.index in PRESOS: continue
    gx, gy = int(math.floor(x / 0.04)), int(math.floor(y / 0.04)); topo = None
    for ix in (gx - 1, gx, gx + 1):
        for iy in (gy - 1, gy, gy + 1):
            for d in grade.get((ix, iy), ()):
                if (d.x - x) ** 2 + (d.y - y) ** 2 < 0.0016 and (topo is None or d.z > topo): topo = d.z
    if topo is not None:
        v.co.z = max(v.co.z, topo + 0.02)
ob.shape_key_add(name="Basis")
kp = ob.shape_key_add(name="plano"); kp.value = 0.0
for i, c in enumerate(plano): kp.data[i].co = c
print("casca inicial: subida máxima", round(max(v.co.z for v in me.vertices) * 100, 1), "cm acima do pescoço")

# 06/10 (3ª tentativa, depois da queda livre que embolava/espetava): a capa é CONSTRUÍDA JÁ VESTIDA, como o barbeiro põe.
# Em cada uma das 144 direções a partir da gola, mede-se o relevo do corpo e da cadeira (topo da malha numa faixa de 2 cm)
# e o pano segue esse relevo 15 mm acima (fora da margem de colisão de 12 mm); onde o relevo cai de repente (frente do peito, joelhos, fora dos braços) o pano
# cai na VERTICAL. O comprimento de cada linha do pano é o do retângulo plano (nada estica). Essa forma é o início e o
# repouso do tecido; a física só cuida do que muda (a canela empurrando a barra) com uma mola fraca de volta para ela.
_log("capa vestida")
DRAPE = globals().get("DRAPE", True)
if DRAPE:
    VJ = {}; ANEIS_IDS = {}
    for vi, (i, u) in ANEL_DE.items():
        n_ = n_do_anel(i); k = int(round(u * n_)) % n_
        VJ[vi] = (i, k * (NB_ // n_)); ANEIS_IDS.setdefault(i, {})[k] = vi
    # relevo exato: raio de cima para baixo saindo do plano da gola (nada acima dela conta), no corpo e na cadeira
    _cv, _cf = [], []
    for _o in CADEIRA:
        _b = len(_cv); _cv += [_o.matrix_world @ v.co for v in _o.data.vertices]; _cf += [tuple(_b + i for i in p.vertices) for p in _o.data.polygons]
    ARV_CAD = BVHTree.FromPolygons(_cv, _cf)
    PS, SMAX = 0.005, 1.3; NS = int(SMAX / PS)
    BAIXO = Vector((0, 0, -1))
    def e_encosto(q):                                                     # atrás do pescoço E entre os braços da cadeira
        return False   # 06/10 16h30: com a criança reclinada o encosto fica perto; a capa deita por cima dele (como na barbearia)
    caminho = {}
    for j in range(NB_):
        a = ANG[j]; ca, sa = math.cos(a), math.sin(a)
        topo = [None] * NS
        dfr = ca * FR.x + sa * FR.y                                        # >0 frente, <0 costas
        for b in range(NS):
            sb = (b + 0.5) * PS; zz = None
            for lat in (-0.04, -0.02, 0.0, 0.02, 0.04):                     # 5 raios lado a lado: o pano atravessa vãos (entre as pernas)
                o_ = centro + Vector((ca * sb - sa * lat, sa * sb + ca * lat, -0.003))
                for arv in (ARV_CORPO, ARV_CAD):
                    if arv is ARV_CAD and e_encosto(o_): continue           # encosto não apoia: nas costas o pano cai pela criança
                    h = arv.ray_cast(o_, BAIXO, 2.0)
                    if h[0] is not None and (zz is None or h[0].z > zz): zz = h[0].z
            if zz is not None: topo[b] = zz - centro.z
        # o pano fica ESTICADO por cima do relevo (como lençol): o caminho é o contorno convexo de cima, a partir da gola;
        # depois do último apoio ele cai na vertical (frente dos joelhos, fora dos braços)
        r0 = r_interno(a)
        apoios = [((b + 0.5) * PS, topo[b] + 0.015) for b in range(NS) if topo[b] is not None and (b + 0.5) * PS > r0 + 0.003]
        cam = [(r0, 0.0)]
        for p_ in apoios:
            while len(cam) >= 2:
                (ax, ay), (bx, by) = cam[-2], cam[-1]
                if (bx - ax) * (p_[1] - ay) - (by - ay) * (p_[0] - ax) >= 0: cam.pop()
                else: break
            cam.append(p_)
        # depois do último apoio o pano cai; se algo embaixo for mais largo (bojo do braço da cadeira, joelho), ele desce
        # empurrado para fora: raio horizontal de fora para dentro em cada altura mede a superfície externa
        s_cai, z_cai = cam[-1]
        for zz in [z_cai - 0.01 * k for k in range(1, 121)]:
            fora = None
            for lat in (-0.04, 0.0, 0.04):
                o_ = centro + Vector((ca * 1.4 - sa * lat, sa * 1.4 + ca * lat, zz))
                for arv in (ARV_CORPO, ARV_CAD):
                    if arv is ARV_CAD and e_encosto(o_): continue
                    h = arv.ray_cast(o_, Vector((-ca, -sa, 0)), 1.4 - r0)
                    if h[0] is not None:
                        sh = (h[0] - centro).to_2d().dot(Vector((ca, sa)))
                        if fora is None or sh > fora: fora = sh
            if fora is not None and fora + 0.015 > s_cai: s_cai = fora + 0.015
            cam.append((s_cai, zz))
        cam.append((cam[-1][0], -5.0))                                     # e daí para baixo, na vertical
        acum = [0.0]
        for (s1, z1), (s2, z2) in zip(cam, cam[1:]): acum.append(acum[-1] + math.hypot(s2 - s1, z2 - z1))
        caminho[j] = (cam, acum)
    def no_caminho(j, l):
        cam, acum = caminho[j]
        for n_ in range(1, len(cam)):
            if acum[n_] >= l:
                t = (l - acum[n_ - 1]) / max(acum[n_] - acum[n_ - 1], 1e-9)
                return cam[n_ - 1][0] + (cam[n_][0] - cam[n_ - 1][0]) * t, cam[n_ - 1][1] + (cam[n_][1] - cam[n_ - 1][1]) * t
        return cam[-1]
    novo = {}
    for vi, (i, j) in VJ.items():
        a = ANG[j]; d = Vector((math.cos(a), math.sin(a), 0))
        L = (BORDA[j] - d * r_interno(a)).length
        s_, z = no_caminho(j, L * i / NR)
        novo[vi] = Vector((d.x * s_, d.y * s_, z))
    for i, porK in ANEIS_IDS.items():                                      # alisa ao longo de cada anel (fora da gola)
        if i <= 1: continue
        ids = [porK[k] for k in sorted(porK)]
        for _ in range(4):
            ps_ = [novo[x].copy() for x in ids]; n_ = len(ids)
            for k in range(n_): novo[ids[k]] = ps_[k] * 0.5 + (ps_[k - 1] + ps_[(k + 1) % n_]) * 0.25
    for kb in ob.data.shape_keys.key_blocks:
        for vi, c in novo.items(): kb.data[vi].co = c
    for vi, c in novo.items(): me.vertices[vi].co = c
    # mola de volta à forma vestida (0,2 deixava deslizar no 2º ciclo). A pala dos ombros (até 10 cm da gola, medidos
    # no pano) fica presa à forma vestida e solta aos poucos até 20 cm: ali o pano amassava e entrava no ombro (os ombros
    # não se mexem nesta animação; numa capa real essa parte fica assentada).
    MOLA_ = globals().get("MOLA", 0.5)
    for vi, (i, j) in VJ.items():
        if vi in PRESOS: continue
        a = ANG[j]; L = (BORDA[j] - Vector((math.cos(a), math.sin(a), 0)) * r_interno(a)).length; l = L * i / NR
        w = 1.0 if l < 0.10 else max(MOLA_, 1.0 - (l - 0.10) / 0.10 * (1.0 - MOLA_))
        # 06/10 16h: o pano do peito (livre) amassava e "andava" sozinho; o tronco não se mexe, então tudo acima do colo fica
        # assentado na forma vestida; só colo, joelhos e barra (onde a canela encosta) ficam soltos
        zc = novo[vi].z
        if zc > -0.28: w = 1.0
        elif zc > -0.38: w = max(w, MOLA_ + (zc + 0.38) / 0.10 * (1.0 - MOLA_))
        gola.add([vi], w, 'REPLACE')
    INICIO = OFF                                                           # já começa vestida: simula só do 80 em diante
    print("capa vestida: z mín %.2f m abaixo da gola" % -min(c.z for c in novo.values()))
_log("prender no pescoço")
pb = G.pose.bones["Neck"]
ob.parent = G; ob.parent_type = 'BONE'; ob.parent_bone = "Neck"
ob.matrix_parent_inverse = (G.matrix_world @ pb.matrix @ Matrix.Translation((0, pb.length, 0))).inverted()   # pai de osso = ponta do osso
ob.location = centro; bpy.context.view_layer.update()
print("toalha no mundo:", tuple(round(x, 3) for x in ob.matrix_world.translation), "pescoço:", tuple(round(x, 3) for x in centro))
# espessura visual
sol = ob.modifiers.new("espessura", 'SOLIDIFY'); sol.thickness = 0.0015; sol.offset = 0
cl = ob.modifiers.new("Tecido", 'CLOTH'); ob.modifiers.move(1, 0)                     # tecido antes da espessura
ss = ob.modifiers.new("liso", 'SUBSURF'); ss.levels = 1; ss.render_levels = 2; ob.modifiers.move(2, 1)   # 06/10: liso (estava facetado): tecido -> liso -> espessura
st = cl.settings; co = cl.collision_settings
# 06/10: 0,15 kg/vértice e rigidez 15 desabava e embolava; 0,2 g/vértice voava (o arrasto do ar não depende da massa)
st.quality = 16; st.mass = 0.05; st.air_damping = 0.1
st.tension_stiffness = 40; st.compression_stiffness = 15; st.shear_stiffness = 15; st.bending_stiffness = 2.0   # náilon encorpado: poucas dobras grandes (0,5 amarrotava como seda)
# 06/10: compressão 40 impedia o disco de enrugar em pregas: a borda abria e o pano subia acima do pescoço (guarda-chuva)
st.tension_damping = 5; st.compression_damping = 5; st.shear_damping = 5; st.bending_damping = 0.5
st.vertex_group_mass = "gola"; st.pin_stiffness = globals().get("PINO", 2.0)
st.rest_shape_key = ob.data.shape_keys.key_blocks["plano"]                            # repouso = disco plano
co.collision_quality = 10; co.distance_min = 0.006; co.use_self_collision = True; co.self_distance_min = 0.003   # 06/10: qualidade 24/16: com menos passos a canela atravessava a barra e o pano ficava preso atrás
co.self_friction = 0.0                                   # 06/10: atrito pano-pano 5 travava as pregas levantadas pela canela
co.use_collision = True
pc = cl.point_cache; pc.frame_start = INICIO; pc.frame_end = FIM
# 06/10: caindo do alto com ar fraco o pano ganhava embalo e torcia em volta do pescoço. No assentamento (0-70) o ar é
# grosso (desce devagar, como o barbeiro ajeitando a capa); do 80 em diante, com os pés balançando, volta ao normal.
st.air_damping = 8.0; st.keyframe_insert("air_damping", frame=0); st.keyframe_insert("air_damping", frame=OFF - 10)
st.air_damping = 0.3; st.keyframe_insert("air_damping", frame=OFF)
# colisores: malha deformada do corpo e malha da cadeira
for o in [CORPO] + CADEIRA:
    m = next((m for m in o.modifiers if m.type == 'COLLISION'), None) or o.modifiers.new("Colisao", 'COLLISION')
    c = o.collision; c.thickness_outer = 0.006; c.thickness_inner = 0.05; c.damping = 0.1
    c.cloth_friction = 0.2 if o is CORPO else 1.5   # 06/10: atrito 8 no corpo fazia a canela levar a capa para cima a cada balanço (catraca)
# 06/10: a capa girava devagar em volta do pescoço com os balanços. Atrito por região, como roupa de verdade: ombros,
# tronco e braços com atrito alto; coxas, canelas e pés só no corpo inteiro, com atrito 0,2.
# O Blender tem um atrito por objeto, então um colisor invisível = cópia da malha do corpo, mascarada nessas regiões e
# deformada pelo mesmo esqueleto (o avatar não muda).
_log("colisor parado")
velho = bpy.data.objects.get("Toalha_colisor_parado")
if velho:
    md = velho.data; bpy.data.objects.remove(velho); bpy.data.meshes.remove(md)
cp = CORPO.copy(); cp.data = CORPO.data.copy(); cp.name = "Toalha_colisor_parado"
bpy.data.collections["Barbearia"].objects.link(cp)
for m in list(cp.modifiers):
    if m.type != 'ARMATURE': cp.modifiers.remove(m)
grp_n = {g.index: g.name for g in cp.vertex_groups}
parado = [v.index for v in cp.data.vertices if v.groups and not grp_n[max(v.groups, key=lambda x: x.weight).group].startswith(
    ("LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftToe", "RightToe", "Head", "LeftUpLeg", "RightUpLeg", "Hips"))]   # coxas fora: o pano que a canela joga no colo tem que escorregar de volta
vg = cp.vertex_groups.new(name="parado"); vg.add(parado, 1.0, 'REPLACE')
mk = cp.modifiers.new("so_parado", 'MASK'); mk.vertex_group = "parado"
cp.modifiers.new("Colisao", 'COLLISION')
c = cp.collision; c.thickness_outer = 0.004; c.thickness_inner = 0.05; c.damping = 0.1; c.cloth_friction = 4.0
cp.hide_render = True; cp.display_type = 'WIRE'; cp.hide_set(True)
print("colisor parado:", len(parado), "vértices")
# assar
_log("antes de assar")
sc.frame_start = INICIO; sc.frame_end = FIM
if globals().get("SO_MONTAR"):
    sc.frame_set(INICIO); print("só montado (sem assar)"); raise SystemExit
sc.frame_set(INICIO)
with bpy.context.temp_override(point_cache=pc, scene=sc, active_object=ob, object=ob):
    bpy.ops.ptcache.free_bake(); bpy.ops.ptcache.bake(bake=True)
sc.frame_set(OFF)
print("Toalha assada:", pc.frame_start, "a", pc.frame_end, "| assado", pc.is_baked, "| vértices", len(me.vertices), "| presos", sum(1 for v in me.vertices if v.groups))
