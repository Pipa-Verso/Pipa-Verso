# 20/10/2026 — exporta as poses de segurar da Reelo Pipas (aprovadas) para o Unity, no MESMO formato de
# tools/animacao/gestos/exportar_gestos_unity.py (rotação de cada osso em relação ao repouso, eixos do Unity, + quadril;
# ossos = corpo + dedos + ForeArmTwist*Bind), lido pelo PoseCalculadaGenies.
# Objeto na mão: matriz do objeto no referencial do armature, por quadro, em eixos do Unity (o, eixo y, eixo z = 9 floats,
# o formato de pipa_na_mao.json). Opcional: glb do objeto (malha do Blender) já no referencial do armature no quadro 0.
# Mede a pele da mão × objeto (distância com sinal: <0 = atravessou).
# Uso (pela fila do Blender visível): globals ACAO, SAIDA_NOME, OBJ (lista de nomes ou prefixos), PAI (objeto cujo
# movimento é o do objeto, ou None = estático), GLB (True/False), ESCALA.
import bpy, json, os, math
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
P = globals()
ACAO = P["ACAO"]; NOME = P["SAIDA_NOME"]; OBJ = P["OBJ"]; PAI = P.get("PAI"); GLB = P.get("GLB", False); ESCALA = P.get("ESCALA", 1.0)
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\unity\out"; os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
G.animation_data.use_nla = False; G.animation_data.action = bpy.data.actions[ACAO]
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))          # Blender -> Unity (igual ao exportar_pose_json.py)
BASE = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
        "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
TORCAO = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
OSSOS = [n for n in BASE + DEDOS + TORCAO if n in pb]
a = bpy.data.actions[ACAO]; N = int(round(a.frame_range[1] - a.frame_range[0])) + 1; F0 = int(round(a.frame_range[0]))
objs = [o for o in bpy.data.objects if o.type in ('MESH', 'CURVE') and any(o.name == n or o.name.startswith(n) for n in OBJ)]
pai = bpy.data.objects.get(PAI) if PAI else None
Ginv = G.matrix_world.inverted()
sc.frame_set(F0); bpy.context.view_layer.update(); PAI0 = pai.matrix_world.inverted() if (pai is not None and GLB) else Matrix.Identity(4)
print("acao", ACAO, N, "quadros; G.matrix_world identidade:", G.matrix_world == Matrix.Identity(4), "; objetos:", len(objs), "pai:", pai.name if pai else None)
rot, quadril, q9 = [], [], []
for k in range(N):
    sc.frame_set(F0 + k); bpy.context.view_layer.update()
    for n in OSSOS:
        D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
        q = (M @ D @ M.transposed()).to_quaternion()
        rot += [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]
    h = M @ pb["Hips"].head; quadril += [round(h.x, 5), round(h.y, 5), round(h.z, 5)]
    if pai is not None or GLB:
        A = Ginv @ ((pai.matrix_world @ PAI0) if pai is not None else Matrix.Identity(4))   # sem pai: a raiz do glb = origem do mundo do Blender
        R = A.to_3x3().normalized(); Ru = M @ R @ M.transposed(); o = M @ A.translation
        q9 += [round(v, 6) for v in (o.x, o.y, o.z, Ru.col[1].x, Ru.col[1].y, Ru.col[1].z, Ru.col[2].x, Ru.col[2].y, Ru.col[2].z)]
json.dump(dict(acao=ACAO + "_APROVADA", fps=30, quadros=N, ossos=OSSOS, rot=rot, quadril=quadril),
          open(os.path.join(SAIDA, "pose_" + NOME + ".json"), "w"))
if q9:
    json.dump(dict(quadros=N, escala=ESCALA, q=q9), open(os.path.join(SAIDA, NOME + "_na_mao.json"), "w"))

# glb com pai: exportado na posição do quadro 0 relativa ao pai (o pai vai para a identidade antes)
# ---- medida: pele das mãos × objeto (quadros 0, 15, 30, 45)
corpo = [o for o in bpy.data.objects if o.type == 'MESH' and any(m.type == 'ARMATURE' and m.object == G for m in o.modifiers) and o.visible_get()]
pior = {}; minimo = {}
for k in range(0, N, 15):
    sc.frame_set(F0 + k); dg = bpy.context.evaluated_depsgraph_get()
    vs, fs = [], []
    for o in objs:
        me = o.evaluated_get(dg).to_mesh(); W = o.matrix_world; b = len(vs)
        vs += [W @ v.co for v in me.vertices]; fs += [tuple(b + i for i in p.vertices) for p in me.polygons]; o.evaluated_get(dg).to_mesh_clear()
    bvh = BVHTree.FromPolygons(vs, fs)
    for l in ("Left", "Right"):
        c = G.matrix_world @ pb[l + "Hand"].head
        for ob in corpo:
            me = ob.evaluated_get(dg).to_mesh(); W = ob.matrix_world
            for v in me.vertices:
                p = W @ v.co
                if (p - c).length > 0.14: continue
                hit = bvh.find_nearest(p)
                if hit[0] is None: continue
                d = (p - hit[0]).length * (1 if (p - hit[0]).dot(hit[1]) >= 0 else -1)
                minimo[l] = min(minimo.get(l, 9), abs(d)); pior[l] = min(pior.get(l, 9), d)
            ob.evaluated_get(dg).to_mesh_clear()
print("pele×objeto: menor distância (mm)", {l: round(v * 1000, 1) for l, v in minimo.items()}, "| pior com sinal (mm, <0 = dentro)", {l: round(v * 1000, 1) for l, v in pior.items()})

if GLB:
    sc.frame_set(F0); bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    caminho = os.path.join(SAIDA, NOME + "_na_mao.glb")
    bpy.ops.export_scene.gltf(filepath=caminho, export_format='GLB', use_selection=True, export_apply=True, export_animations=False,
                              export_yup=True, export_image_format='JPEG', export_jpeg_quality=85)
    print("glb", caminho, os.path.getsize(caminho) // 1024, "KB")
sc.frame_set(F0)
print("exportado", NOME, N, "quadros", len(OSSOS), "ossos")
