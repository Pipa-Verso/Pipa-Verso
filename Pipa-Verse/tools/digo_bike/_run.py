ACAO = "montar_bmx_APROVADA"; NO_ALTURA = {"Left": 0.036, "Right": 0.038}; FRENTE_NO = {"Left": 0.024, "Right": 0.028}; LATERAL = {"Left": 0.0, "Right": 0.0}
# Contatos do Digo (esqueleto Genies, corpo maior) numa ação do jogador: mãos onde as mãos do jogador seguram,
# sola onde a sola do jogador apoia, raiz das pernas onde fica a do jogador (+ SELIM). Grava a ação "digo_<ACAO>"
# no Digo_genies; a ação do jogador NÃO é alterada.
import bpy, math
from mathutils import Vector, Matrix

ACAO = globals().get("ACAO", "pedalar_sentado_bmx_APROVADA")
SAIDA = "digo_" + ACAO.replace("_APROVADA", "")
SELIM = Vector(globals().get("SELIM", (0.0, 0.0, 0.0)))
G = bpy.data.objects["Genies"]; N = bpy.data.objects["Digo_genies"]
sc = bpy.context.scene
LADOS = ("Left", "Right")

def por(obj, nome):
    obj.animation_data_create(); a = bpy.data.actions[nome] if nome else None; obj.animation_data.action = a
    if a and obj.animation_data.action_slot is None and len(a.slots): obj.animation_data.action_slot = a.slots[0]

G.hide_set(False)                      # o esqueleto do jogador precisa ser avaliado (as malhas dele seguem escondidas)
# BMX no estado da ação: montar = inclinação aprovada (montar_bmx_bike_APROVADA); parado = 2° p/ esquerda, pedais na vertical;
# pedalar = em pé, pedivela/rodas com as ações do pedalar
_bmx = bpy.data.objects["BMX_Azul"]; _bmx.rotation_mode = 'XYZ'
_bmx.animation_data_create()
if ACAO.startswith("montar"):
    por(_bmx, "montar_bmx_bike_APROVADA")
else:
    _bmx.animation_data.action = None
    _bmx.rotation_euler = (0, __import__("math").radians(2.0) if ACAO.startswith("parado") else 0.0, 0)
for _o in _bmx.children:
    _n = _o.get("acao_pedalar")
    if ACAO.startswith("pedalar") and _n and _n in bpy.data.actions: por(_o, _n)
    elif _o.animation_data: _o.animation_data.action = None
por(G, ACAO); N.matrix_world = G.matrix_world.copy()
a_fonte = bpy.data.actions[ACAO]
Q0, Q1 = int(a_fonte.frame_range[0]), int(a_fonte.frame_range[1])

def m3(m): return m.to_3x3().normalized()
def pw(arm, n): return arm.matrix_world @ arm.pose.bones[n].matrix
def hw(arm, n): return arm.matrix_world @ arm.pose.bones[n].head

# pontos de contato no referencial do osso (repouso), medidos na malha de cada um
def malhas(arm): return [o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == arm]
def sola_local(arm, L):
    b = arm.data.bones; bola = arm.matrix_world @ b[f"{L}ToeBase"].head_local
    zs = [(o.matrix_world @ v.co).z for o in malhas(arm) for v in o.data.vertices if ((o.matrix_world @ v.co).xy - bola.xy).length < 0.03]
    s = Vector((bola.x, bola.y, min(zs))); R = arm.matrix_world @ b[f"{L}Foot"].matrix_local
    return m3(R).inverted() @ (s - R.translation)
def palma_local(arm, L):
    b = arm.data.bones; p = arm.matrix_world @ ((b[f"{L}Hand"].head_local + b[f"{L}HandMiddle1"].head_local) * 0.5)
    R = arm.matrix_world @ b[f"{L}Hand"].matrix_local
    return m3(R).inverted() @ (p - R.translation)
# repouso medido com as duas armaduras na mesma posição de repouso do objeto
SOLA = {(a.name, L): sola_local(a, L) for a in (G, N) for L in LADOS}
PALMA = {(a.name, L): palma_local(a, L) for a in (G, N) for L in LADOS}

# ---------------- manopla (mesmas medidas do pedalar do jogador: centro relativo à BMX, eixo = X da BMX, Ø 4,2 cm)
BMX = bpy.data.objects["BMX_Azul"]
MANOPLA = {"Left": Vector((0.206, -0.571, 0.920)), "Right": Vector((-0.201, -0.571, 0.921))}
R_MANOPLA = 0.0216
EIXO = (BMX.matrix_world.to_3x3() @ Vector((1, 0, 0))).normalized()
def centro_manopla(L): return BMX.matrix_world @ MANOPLA[L]
def dist_eixo(p, c): v = p - c; return (v - EIXO * v.dot(EIXO)).length
# grossura da mão/dedos do Digo, medida na malha (repouso): nó do dedo médio → pele da palma; raio de cada dedo
CORPO = bpy.data.objects["Digo_corpo"]
from mathutils.geometry import intersect_point_line
def _seg(p, a, b): t = max(0.0, min(1.0, intersect_point_line(p, a, b)[1])); return (p - (a + (b - a) * t)).length
N.data.pose_position = 'REST'; bpy.context.view_layer.update()
GI = {g.index: g.name for g in CORPO.vertex_groups}
RAIO_DEDO = {}
for L in LADOS:
    for d in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        n = f"{L}Hand{d}2"; a = N.matrix_world @ N.data.bones[n].head_local; b = N.matrix_world @ N.data.bones[n].tail_local
        ds = sorted(_seg(CORPO.matrix_world @ v.co, a, b) for v in CORPO.data.vertices
                    if v.groups and GI[max(v.groups, key=lambda x: x.weight).group] == n)
        RAIO_DEDO[(L, d)] = ds[len(ds) * 3 // 4] if ds else 0.009
N.data.pose_position = 'POSE'; bpy.context.view_layer.update()
print("raio dos dedos (mm):", {k: round(v * 1000, 1) for k, v in RAIO_DEDO.items()})

def por_mundo(n, R3, cabeca=None):
    pb = N.pose.bones[n]
    if cabeca is None: cabeca = hw(N, n)
    M = R3.to_4x4(); M.translation = cabeca
    pb.matrix = N.matrix_world.inverted() @ M
    bpy.context.view_layer.update()

def ajuste_2ossos(a, b, c, alvo):
    R = hw(N, a); K = hw(N, b); T0 = hw(N, c)
    u = K - R; w = T0 - K; l1, l2 = u.length, w.length
    d = min(max((alvo - R).length, abs(l1 - l2) + 1e-4), l1 + l2 - 1e-4)
    bq = math.acos(max(-1.0, min(1.0, (d * d - l1 * l1 - l2 * l2) / (2 * l1 * l2))))
    n = u.cross(w)
    Ra, Rb, Rc = m3(pw(N, a)), m3(pw(N, b)), m3(pw(N, c))
    if n.length > 1e-6:
        rb = Matrix.Rotation(bq - u.angle(w), 3, n.normalized()); Rb = rb @ Rb; w = rb @ w
    q = (u + w).rotation_difference(alvo - R).to_matrix()
    por_mundo(a, q @ Ra, R); por_mundo(b, q @ Rb); por_mundo(c, Rc)

NOMES_DEDOS = [f"{L}Hand{d}{k}" for L in LADOS for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
FOLGA = 0.001                                   # pele a 1 mm da manopla (encostada, sem entrar)
_GI = {g.index: g.name for g in CORPO.vertex_groups}
def _idx(pref): return [v.index for v in CORPO.data.vertices if v.groups and _GI[max(v.groups, key=lambda x: x.weight).group].startswith(pref)]
IDX = {}
for L in LADOS:
    for d in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        for k in (1, 2, 3): IDX[(L, d, k)] = _idx(f"{L}Hand{d}{k}")
    IDX[(L, "palma")] = [i for i in _idx(f"{L}Hand") if not any(i in IDX[(L, d, k)] for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))]
def pele_min(idx, c):
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    r = min(dist_eixo(M @ me.vertices[i].co, c) for i in idx) if idx else 9.0
    ev.to_mesh_clear(); return r
def rot(pb, a): pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
def dobrar_ate_tocar(pb, idx, c, a_max=115):
    """Dobra a falange de 0 até a pele (dela e das seguintes) encostar na manopla; passo 3°, depois 0,5°."""
    lim = R_MANOPLA + FOLGA; a_ok = 0.0
    for a in range(0, a_max + 1, 3):
        rot(pb, a)
        if pele_min(idx, c) <= lim: break
        a_ok = a
    a = a_ok
    while a + 0.5 <= a_max:
        rot(pb, a + 0.5)
        if pele_min(idx, c) <= lim: break
        a += 0.5
    rot(pb, a); return a
LIM_JUNTA = {1: 90, 2: 110, 3: 80}            # limites de uma mão de verdade (base, meio, ponta)
def fechar(L):
    """Mão fechando como de verdade: cada falange dobra até a PELE encostar na manopla (1ª, depois 2ª, depois 3ª);
    o polegar fecha por baixo até encostar. Calculado uma vez; os quadros repetem."""
    c = centro_manopla(L); log = {}
    for d in ("Index", "Middle", "Ring", "Pinky", "Thumb"):
        for k in (1, 2, 3): rot(N.pose.bones[f"{L}Hand{d}{k}"], 0)
    for d in ("Index", "Middle", "Ring", "Pinky"):
        log[d] = [dobrar_ate_tocar(N.pose.bones[f"{L}Hand{d}{k}"], sum((IDX[(L, d, j)] for j in range(k, 4)), []), c, LIM_JUNTA[k]) for k in (1, 2, 3)]
    # polegar: a mesma rotação do polegar do jogador (por baixo da manopla); se a pele entrar, abre de 2 em 2°
    t = [N.pose.bones[f"{L}HandThumb{k}"] for k in (1, 2, 3)]; idx_t = sum((IDX[(L, "Thumb", j)] for j in (1, 2, 3)), [])
    for k, b in enumerate(t, 1):
        b.rotation_mode = 'QUATERNION'; b.rotation_quaternion = G.pose.bones[f"{L}HandThumb{k}"].matrix_basis.to_quaternion()
    abre = 0
    while pele_min(idx_t, c) <= R_MANOPLA + FOLGA and abre < 40:
        abre += 2
        for b in t[1:]:
            e = b.rotation_quaternion.to_euler(); e.x -= math.radians(2); b.rotation_quaternion = e.to_quaternion()
    melhor = ("igual ao jogador", "abriu %d°" % abre)
    log["Thumb"] = melhor
    for b in [N.pose.bones[n] for n in NOMES_DEDOS if n.startswith(L)]:
        m = b.matrix_basis.copy(); b.rotation_mode = 'QUATERNION'; b.matrix_basis = m
    bpy.context.view_layer.update()
    print(L, "dedos (graus):", log, "palma→eixo mm", round(pele_min(IDX[(L, "palma")], c) * 1000, 1))

DEDOS = None
NO_ALTURA = dict(globals().get("NO_ALTURA", {}))
# linha dos nós (indicador→mindinho) no referencial da mão do Digo, repouso
NOS = {}
for L in LADOS:
    b = N.data.bones; R0 = m3(N.matrix_world @ b[f"{L}Hand"].matrix_local)
    NOS[L] = R0.inverted() @ (N.matrix_world.to_3x3() @ (b[f"{L}HandPinky1"].head_local - b[f"{L}HandIndex1"].head_local))
FRENTE_NO = dict(globals().get("FRENTE_NO", {}))
LATERAL = dict(globals().get("LATERAL", {}))   # nó do médio no meio da manopla (+ = para fora)
poses = {}; erros = []
for q in range(Q0, Q1 + 1):
    por(N, ACAO); sc.frame_set(q)
    base = {pb.name: pb.matrix_basis.copy() for pb in N.pose.bones}
    por(N, None)
    for pb in N.pose.bones: pb.matrix_basis = base[pb.name]
    bpy.context.view_layer.update()
    # quadril: raiz das pernas no lugar da do jogador
    meio_g = (hw(G, "LeftUpLeg") + hw(G, "RightUpLeg")) * 0.5
    meio_n = (hw(N, "LeftUpLeg") + hw(N, "RightUpLeg")) * 0.5
    por_mundo("Hips", m3(pw(N, "Hips")), hw(N, "Hips") + (meio_g - meio_n) + SELIM)
    for L in LADOS:
        Gf = pw(G, f"{L}Foot"); sola = Gf.translation + m3(Gf) @ SOLA[(G.name, L)]
        Rf = m3(pw(N, f"{L}Foot"))
        ajuste_2ossos(f"{L}UpLeg", f"{L}Leg", f"{L}Foot", sola - Rf @ SOLA[(N.name, L)])
        Rh = m3(pw(G, f"{L}Hand"))                        # orientação de mão do jogador (ossos iguais)…
        k_w = Rh @ NOS[L]                                  # …girada para a linha dos nós ficar paralela à manopla
        Rh = k_w.rotation_difference(EIXO if k_w.dot(EIXO) > 0 else -EIXO).to_matrix() @ Rh
        c = centro_manopla(L)
        no_g = hw(G, f"{L}HandMiddle1"); v = no_g - c; v = v - EIXO * v.dot(EIXO); acima = v.normalized()
        fr = hw(G, f"{L}HandMiddle2") - no_g; fr -= EIXO * fr.dot(EIXO); fr -= acima * fr.dot(acima); fr.normalize()
        # manopla na dobra da palma: os nós dos dedos ficam FRENTE_NO à frente do eixo e NO_ALTURA acima dele
        no_alvo = c + acima * NO_ALTURA.get(L, R_MANOPLA + 2 * RAIO_DEDO[(L, "Middle")]) + fr * FRENTE_NO.get(L, 0.012) + EIXO * (LATERAL.get(L, 0.0) * (1 if L == "Left" else -1))
        off = m3(pw(N, f"{L}Hand")).inverted() @ (hw(N, f"{L}HandMiddle1") - hw(N, f"{L}Hand"))
        palma = no_alvo
        ajuste_2ossos(f"{L}Arm", f"{L}ForeArm", f"{L}Hand", no_alvo - Rh @ off)
        Mh = Rh.to_4x4(); Mh.translation = hw(N, f"{L}Hand"); N.pose.bones[f"{L}Hand"].matrix = N.matrix_world.inverted() @ Mh
        bpy.context.view_layer.update()
        Nf = pw(N, f"{L}Foot"); Nh = pw(N, f"{L}Hand")
        erros.append((((Nf.translation + m3(Nf) @ SOLA[(N.name, L)]) - sola).length * 100,
                      (hw(N, f"{L}HandMiddle1") - palma).length * 100))
    # dedos: fecham na manopla UMA vez (quadro inicial) e repetem em todos os quadros (sem busca por quadro = sem tremor)
    if DEDOS is None:
        DEDOS = {}
        for L in LADOS: fechar(L)
        DEDOS = {n: N.pose.bones[n].matrix_basis.copy() for n in NOMES_DEDOS}
    else:
        for n, m in DEDOS.items(): N.pose.bones[n].matrix_basis = m
        bpy.context.view_layer.update()
    poses[q] = {pb.name: pb.matrix_basis.copy() for pb in N.pose.bones}

# grava a ação nova (sem avaliar no meio: a pose de cada quadro vai direto para as chaves)
if SAIDA in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[SAIDA])
nova = bpy.data.actions.new(SAIDA); nova.use_fake_user = True
N.animation_data.action = nova
for q, ps in poses.items():
    for pb in N.pose.bones:
        pb.rotation_mode = 'QUATERNION'; pb.matrix_basis = ps[pb.name]
        pb.keyframe_insert("location", frame=q, group=pb.name)
        pb.keyframe_insert("rotation_quaternion", frame=q, group=pb.name)
G.hide_set(True)
sc.frame_set(Q0)
print("ação", SAIDA, "quadros", Q0, Q1, "SELIM", tuple(SELIM))
print("erro máx sola %.2f cm, nó do dedo %.2f cm" % (max(e[0] for e in erros), max(e[1] for e in erros)))
bpy.ops.wm.save_mainfile(); print("salvo")
