# Exporta para o Unity (só leitura das ações aprovadas): poses planar/pegar/guardar (com dedos) e a pipa do planador
# (malha em coordenadas do Unity, formas da seda, posição/rotação/forma/visível por quadro de cada clipe).
import bpy, sys, json
from mathutils import Matrix
R = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
CLIPES = (("pose_planar", "planar_APROVADA", "pipa_planar"), ("pose_pegar_pipa", "pegar_pipa_APROVADA", "pipa_pegar"),
          ("pose_guardar_pipa", "guardar_pipa_APROVADA", "pipa_guardar"))
for arq, acao, _ in CLIPES:
    sys.argv = ["blender", "--", R + arq + ".json", acao]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
def m3(v): return M @ v
# ---- malha: a do planar (seda moldada pela mão) + formas da seda do pegar (mao_06..09)
PK = bpy.data.objects["pipa_pegar"]; me = PK.data
kb = me.shape_keys.key_blocks
FORMAS = ["mao", "mao_06", "mao_07", "mao_08", "mao_09"]
base = kb["mao"]
seda_idx = sorted({i for p in me.polygons if p.material_index == 0 for i in p.vertices})
verts = [list(map(lambda x: round(x, 5), m3(base.data[i].co))) for i in range(len(me.vertices))]
tri = {0: [], 1: []}
me.calc_loop_triangles()
for t in me.loop_triangles:
    a_, b_, c_ = t.vertices
    tri[me.polygons[t.polygon_index].material_index].extend([a_, c_, b_])     # inverte a ordem (Unity é mão esquerda)
formas = {n: [round((M @ kb[n].data[i].co).y, 5) for i in seda_idx] for n in FORMAS}
# ---- por clipe: matriz da pipa no espaço do armature (convertida), forma ativa e se está visível
Ginv = G.matrix_world.inverted()
clipes = {}
for arq, acao, nobj in CLIPES:
    K = bpy.data.objects[nobj]; hid = K.hide_get(); K.hide_set(False)
    G.animation_data.action = bpy.data.actions[acao]
    f0, f1 = map(int, bpy.data.actions[acao].frame_range)
    q = []
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        Mk = Ginv @ K.matrix_world
        Ru = M @ Mk.to_3x3() @ M.transposed(); qu = Ru.to_quaternion(); t = M @ Mk.translation
        vis = not K.hide_viewport
        forma = "mao"
        if K.data.shape_keys:
            ativos = [k.name for k in K.data.shape_keys.key_blocks if k.name != "Basis" and k.value > 0.5]
            forma = ativos[0] if ativos else "Basis"
        q.append([round(t.x, 5), round(t.y, 5), round(t.z, 5), round(qu.x, 6), round(qu.y, 6), round(qu.z, 6), round(qu.w, 6),
                  FORMAS.index(forma) if forma in FORMAS else -1, 1 if vis else 0])
    K.hide_set(hid)
    clipes[arq] = q
    print(arq, len(q), "formas usadas:", sorted({x[7] for x in q}), "visível:", sum(x[8] for x in q), "de", len(q))
json.dump(dict(verts=[c for v in verts for c in v], tri_seda=tri[0], tri_vareta=tri[1], seda_idx=seda_idx,
               formas=FORMAS, forma_y=[formas[n] for n in FORMAS], clipes=clipes),
          open(R + "pipa_planador.json", "w"))
G.animation_data.action = bpy.data.actions["guardar_pipa_APROVADA"]
print("pipa_planador.json:", len(verts), "vértices,", len(tri[0]) // 3, "+", len(tri[1]) // 3, "triângulos")
