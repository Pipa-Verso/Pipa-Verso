# Exporta a barbearia APROVADA (06/10/2026) para o Unity, sem simular nada de novo:
# 1) pose_cadeira_sentado.json: ação barbearia_sentado_APROVADA (120 q) no formato de Animacoes/CMU/exportar_pose_json.py
#    (rotações por osso relativas ao repouso + quadril, no referencial do armature = ponto "cena" da cadeira);
# 2) capa_barbearia.bytes: capa (malha do tecido, sem liso/espessura) e gola, quadro a quadro durante UM ciclo
#    (quadros 200-319 do cache = 2º ciclo da ação, alinhado com a pose: quadro 200 = quadro 0 da ação), no mesmo
#    referencial e eixos do Unity. Formato (little-endian): "CAPA", int versao=1, int quadros, e para [capa, gola]:
#    int nVert, int nTri*3, int[] índices; depois, por quadro: float[] capa (x,y,z), float[] gola (x,y,z), base do pescoço (x,y,z).
#    versao 2 (06/10): + base do pescoço por quadro, para o Unity ancorar a capa no pescoço real do avatar.
# Uso: pela fila do Blender da barbearia (barbearia_genies.blend). Saída em SAIDA (pasta).
import bpy, sys, json, math, struct, os
from mathutils import Matrix
SAIDA = globals().get("SAIDA", r"D:\Pipa Verse\Pipa-Verse\tools\animacao\export_unity")
os.makedirs(SAIDA, exist_ok=True)
sc = bpy.context.scene
G = bpy.data.objects["Genies"]; pb = G.pose.bones; bones = G.data.bones
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))          # Blender -> Unity (igual ao exportar_pose_json.py)
INV = G.matrix_world.inverted()
OSSOS = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
         "RightShoulder", "RightArm", "RightForeArm", "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
         "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]
OFF, N = 200, 120

# ---- 1) pose: lida pela própria cena (NLA com a ação aprovada, quadros 200..319 = ação 0..119)
rot, quadril = [], []
for k in range(N):
    sc.frame_set(OFF + k)
    linha = []
    for n in OSSOS:
        D = pb[n].matrix.to_3x3() @ bones[n].matrix_local.to_3x3().inverted()
        q = (M @ D @ M.transposed()).to_quaternion()
        linha += [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]
    rot += linha
    h = M @ pb["Hips"].head
    quadril += [round(h.x, 5), round(h.y, 5), round(h.z, 5)]
json.dump(dict(acao="barbearia_sentado_APROVADA", fps=30, quadros=N, ossos=OSSOS, rot=rot, quadril=quadril),
          open(os.path.join(SAIDA, "pose_cadeira_sentado.json"), "w"))

# ---- 2) capa + gola por quadro (sem liso/espessura: o Unity desenha as duas faces)
capa = bpy.data.objects["Toalha"]; gola = bpy.data.objects["Toalha_gola"]
desligados = []
for o in (capa, gola):
    for m in o.modifiers:
        if m.type in ('SUBSURF', 'SOLIDIFY') and m.show_viewport: m.show_viewport = False; desligados.append(m)
def tris(o):
    me = o.data; me.calc_loop_triangles()
    return [i for t in me.loop_triangles for i in t.vertices]
T_capa, T_gola = tris(capa), tris(gola)
quadros = []
for k in range(N):
    sc.frame_set(OFF + k); dg = bpy.context.evaluated_depsgraph_get(); uma = []
    for o in (capa, gola):
        me = o.evaluated_get(dg).to_mesh()
        for v in me.vertices:
            p = M @ (INV @ (o.matrix_world @ v.co)); uma += [p.x, p.y, p.z]
        o.evaluated_get(dg).to_mesh_clear()
    pn = M @ pb["Neck"].head; uma += [pn.x, pn.y, pn.z]                  # base do pescoço (âncora no Unity)
    quadros.append(uma)
for m in desligados: m.show_viewport = True
# emenda do laço sem pulo: o quadro "seguinte" ao último deveria ser o primeiro; a diferença (estimada pelo último passo)
# é distribuída suavemente pelos últimos 20 quadros (menos de 1 mm por quadro), sem mexer no resto
_ult = quadros[-1]; _pen = quadros[-2]
_D = [quadros[0][i] - (2 * _ult[i] - _pen[i]) for i in range(len(_ult))]
for k in range(N - 20, N):
    t = (k - (N - 20) + 1) / 21.0; w = t * t * (3 - 2 * t)
    quadros[k] = [quadros[k][i] + _D[i] * w for i in range(len(_ult))]
nc, ng = len(capa.data.vertices), len(gola.data.vertices)
assert all(len(q) == 3 * (nc + ng + 1) for q in quadros)
with open(os.path.join(SAIDA, "capa_barbearia.bytes"), "wb") as f:
    f.write(b"CAPA"); f.write(struct.pack("<ii", 2, N))
    for nv, T in ((nc, T_capa), (ng, T_gola)):
        f.write(struct.pack("<ii", nv, len(T))); f.write(struct.pack("<%di" % len(T), *T))
    for q in quadros: f.write(struct.pack("<%df" % len(q), *q))
# emenda do laço (319 -> 200): quanto o pano pula, comparado ao passo normal entre quadros
def dist(a, b): return max(math.dist(a[i:i + 3], b[i:i + 3]) for i in range(0, 3 * nc, 3))
passo = max(dist(quadros[k], quadros[k + 1]) for k in range(N - 1))
print("pose: %d quadros | capa %d vért %d tri | gola %d vért | emenda do laço %.1f mm (maior passo normal %.1f mm)" % (
    N, nc, len(T_capa) // 3, ng, dist(quadros[-1], quadros[0]) * 1000, passo * 1000))
print("arquivos:", os.listdir(SAIDA), "| tamanho capa %.1f MB" % (os.path.getsize(os.path.join(SAIDA, "capa_barbearia.bytes")) / 1e6))
sc.frame_set(80)
