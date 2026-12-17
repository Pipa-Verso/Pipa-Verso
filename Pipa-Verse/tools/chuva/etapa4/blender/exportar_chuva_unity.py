# CHUVA ETAPA 4 (19/10/2026): exporta as 3 animações APROVADAS da chuva + o guarda-chuva APROVADO para o Unity, pelo MESMO
# caminho dos gestos aprovados (tools/animacao/gestos/exportar_gestos_unity.py): pose_*.json lido pelo PoseCalculadaGenies
# (rotação de cada osso relativa ao repouso, eixos do Unity, + quadril) e o objeto na mão no REFERENCIAL ANATÔMICO da mão direita
# (punho→médio, mindinho→indicador, palma), em unidades de comprimento da mão — o Unity refaz o referencial pelos ossos de cada NPC.
# Diferença dos gestos: o guarda-chuva tem encaixe POR QUADRO (o gerador do lote 6 encaixou o cabo no oco da mão em cada quadro).
# Também mede: velocidade natural dos ciclos de andar (pé de apoio), deriva do quadril, penetração mão×cabo e qual mão segura.
# Só lê e exporta: NÃO salva o .blend (o arquivo APROVADO fica intocado; ações/objeto voltam ao que eram no fim).
import bpy, json, os, math
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\chuva\etapa4\export"
os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
GC = bpy.data.objects["GuardaChuva"]
acao_G0 = G.animation_data.action; acao_GC0 = GC.animation_data.action if GC.animation_data else None; quadro0 = sc.frame_current
nla0 = G.animation_data.use_nla
G.animation_data.use_nla = False
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))          # Blender → Unity (o mesmo dos gestos)
BASE = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
TORCAO = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
OSSOS = [n for n in BASE + DEDOS + TORCAO if n in pb]

# arquivo Unity -> (ação do corpo, ação do guarda-chuva, é laço de andar)
CLIPES = {"pose_chuva_andar_guarda_chuva": ("andar_guarda_chuva_APROVADA", "andar_guarda_chuva_guarda_APROVADA", True),
          "pose_chuva_parado_guarda_chuva": ("parado_guarda_chuva_APROVADA", "parado_guarda_chuva_guarda_APROVADA", False),
          "pose_chuva_gola": ("chuva_APROVADA", None, True)}


def ref_mao(l="Right"):
    Mw = G.matrix_world
    W = Mw @ pb[l + 'Hand'].head; e = (Mw @ pb[l + 'HandMiddle1'].head - W); Lm = e.length; e = e.normalized()
    lg = (Mw @ pb[l + 'HandIndex1'].head) - (Mw @ pb[l + 'HandPinky1'].head); lg = (lg - e * lg.dot(e)).normalized()
    pa = (-e.cross(lg)).normalized()
    return W, e, lg, pa, Lm


def comp(v, e, lg, pa): return [round(v.dot(e), 6), round(v.dot(lg), 6), round(v.dot(pa), 6)]


def corpo_malhas():
    return [o for o in bpy.data.objects if o.type == 'MESH' and o.parent == G or (o.type == 'MESH' and any(m.type == 'ARMATURE' and m.object == G for m in o.modifiers))]


CORPO = corpo_malhas()
print("malhas do corpo:", [o.name for o in CORPO])
# vértices da mão (grupos RightHand*/LeftHand*, peso > 0,3) por malha
MAOS = {}
for o in CORPO:
    idx = {g.index: g.name for g in o.vertex_groups if g.name.startswith(("RightHand", "LeftHand"))}
    if not idx: continue
    lst = []
    for v in o.data.vertices:
        for g in v.groups:
            if g.group in idx and g.weight > 0.3: lst.append((v.index, "Right" if idx[g.group].startswith("Right") else "Left")); break
    if lst: MAOS[o.name] = lst
print("vértices de mão:", {k: len(v) for k, v in MAOS.items()})

dg = bpy.context.evaluated_depsgraph_get()
relatorio = {}
for arq, (acao, acao_gc, laco) in CLIPES.items():
    a = bpy.data.actions[acao]; G.animation_data.action = a
    if acao_gc: GC.animation_data.action = bpy.data.actions[acao_gc]
    fim = int(round(a.frame_range[1]))
    # laço: o último quadro repete o primeiro? (então não exporta duplicado, como nos gestos)
    sc.frame_set(0); bpy.context.view_layer.update()
    r0 = {n: pb[n].matrix.copy() for n in ("Hips", "LeftFoot", "RightHand")}
    sc.frame_set(fim); bpy.context.view_layer.update()
    dup = max((pb[n].matrix.translation - r0[n].translation).length for n in r0) < 1e-3 and \
          max(abs(pb[n].matrix.to_quaternion().rotation_difference(r0[n].to_quaternion()).angle) for n in r0) < 1e-2
    N = fim if dup else fim + 1
    rot, quadril, gc_q = [], [], []
    pes = {"Left": [], "Right": []}
    pen_max = 0.0; pen_q = -1; vao_dir = 9.0; dist_esq = 9.0; mao_quadro = []
    for k in range(N):
        sc.frame_set(k); bpy.context.view_layer.update()
        for n in OSSOS:
            D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
            q = (M @ D @ M.transposed()).to_quaternion()
            rot += [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]
        h = M @ pb["Hips"].head; quadril += [round(h.x, 5), round(h.y, 5), round(h.z, 5)]
        for l in pes: pes[l].append(pb[l + "Foot"].head.copy())          # espaço da armature (Blender)
        if acao_gc:
            W, e, lg, pa, Lm = ref_mao("Right")
            Mo = GC.matrix_world; R = Mo.to_3x3(); s = R.col[0].length; R = R.normalized()
            gc_q.append(dict(c=[round(c / Lm, 6) for c in comp(Mo.translation - W, e, lg, pa)],
                             z=comp(R.col[2], e, lg, pa), y=comp(R.col[1], e, lg, pa), s=round(s / Lm, 6)))
            # penetração mão × guarda-chuva (malha avaliada no quadro) e qual mão está no cabo
            gce = GC.evaluated_get(dg); me = gce.to_mesh()
            bvh = BVHTree.FromPolygons([GC.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
            gce.to_mesh_clear()
            for o in CORPO:
                if o.name not in MAOS: continue
                oe = o.evaluated_get(dg); mm = oe.to_mesh(); Mw = o.matrix_world
                for vi, lado in MAOS[o.name]:
                    p = Mw @ mm.vertices[vi].co
                    loc, nor, fi, d = bvh.find_nearest(p)
                    if loc is None: continue
                    if lado == "Left": dist_esq = min(dist_esq, d); continue
                    dentro = (p - loc).dot(nor) < 0
                    if dentro and d > pen_max: pen_max = d; pen_q = k
                    if not dentro: vao_dir = min(vao_dir, d)
                oe.to_mesh_clear()
    # velocidade natural (laços de andar): pé de apoio (o mais baixo) recua em relação ao quadril; média dos dois pés
    vnat = None; deriva = None
    if laco:
        vs = []
        for l, lst in pes.items():
            zmin = min(p.z for p in lst)
            for k in range(N):
                k2 = (k + 1) % N
                if lst[k].z < zmin + 0.012 and lst[k2].z < zmin + 0.012:
                    vs.append((lst[k2].xy - lst[k].xy).length * 30.0)
        vs.sort(); vnat = round(vs[len(vs) // 2], 4) if vs else None
        q0 = Vector(quadril[0:3]); qn = Vector(quadril[-3:]); deriva = [round(c, 4) for c in (qn - q0)]
    alt_quadril = round(sum(quadril[1::3]) / N, 4)
    d = dict(acao=acao, fps=30, quadros=N, ossos=OSSOS, rot=rot, quadril=quadril)
    json.dump(d, open(os.path.join(SAIDA, arq + ".json"), "w"))
    info = dict(acao=acao, quadros=N, laco_ultimo_repete=dup, velocidade_natural_blender=vnat, deriva_quadril_unity=deriva,
                altura_quadril_media_blender=alt_quadril)
    if acao_gc:
        info.update(mao_cabo_penetracao_max_mm=round(pen_max * 1000, 2), quadro_pior=pen_q, vao_min_mao_direita_mm=round(vao_dir * 1000, 2) if vao_dir < 9 else None,
                    mao_esquerda_ate_guarda_chuva_min_mm=round(dist_esq * 1000, 1))
        json.dump(dict(objeto="guarda_chuva", acao=acao_gc, fps=30, quadros=N, mao_m=round(ref_mao("Right")[4], 5), quadro=gc_q,
                       nota="por quadro, no referencial anatômico da mão DIREITA (x punho→base do médio = 1 comprimento de mão; y mindinho→indicador; z palma). c = origem do objeto (meio da pegada do cabo); z = eixo da haste (Z do modelo, para a copa); y = Y do modelo; s = escala do objeto ÷ comprimento da mão (malha em unidades do modelo: copa de 1 m)."),
                  open(os.path.join(SAIDA, "objeto_" + arq.replace("pose_chuva_", "") + ".json"), "w"))
    relatorio[arq] = info
    print(arq, info)

# ---- modelo do guarda-chuva: cópia sem animação, na origem, escala 1 (copa de 1 m), exportada sozinha em .glb
bpy.ops.object.select_all(action='DESELECT')
cop = GC.copy(); cop.data = GC.data.copy(); cop.animation_data_clear(); cop.name = "GuardaChuva_export"
sc.collection.objects.link(cop); cop.matrix_world = Matrix.Identity(4)
cop.select_set(True); bpy.context.view_layer.objects.active = cop
mats = []
for m in cop.data.materials:
    tex = [n.image.filepath for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image] if m and m.use_nodes else []
    mats.append((m.name if m else None, tex))
print("materiais:", mats)
print("vértices", len(cop.data.vertices), "faces", len(cop.data.polygons), "dimensões (m)", tuple(round(x, 3) for x in cop.dimensions))
glb = os.path.join(SAIDA, "GuardaChuva.glb")
bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', use_selection=True, export_animations=False, export_apply=True,
                          export_yup=True, export_image_format='AUTO')
bpy.data.objects.remove(cop);
relatorio["modelo"] = dict(arquivo=glb, materiais=mats)
json.dump(relatorio, open(os.path.join(SAIDA, "relatorio_export.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)

# devolve o arquivo como estava (nada salvo)
G.animation_data.action = acao_G0; G.animation_data.use_nla = nla0
if GC.animation_data: GC.animation_data.action = acao_GC0
sc.frame_set(quadro0)
print("sujo (não salvar):", bpy.data.is_dirty)
