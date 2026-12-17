# t06: para cada peça (e altura do rolinho), quanto cada mão da pose aprovada precisa andar AO LONGO DO EIXO para a malha da mão
# ficar a ALVO mm da malha da peça (mão rígida no quadro 0; o t06_conferir.py confere depois com o IK de verdade em todos os quadros).
import bpy, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA_FBX = RAIZ + r"\tools\pedidos_2026-11-26b\modelos\novo\Resources\Pipa"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; M = bpy.data.objects["Default"]; car = bpy.data.objects["carretel_manivela"]
ALVO = globals().get("ALVO", 0.003)
G.animation_data.action = bpy.data.actions["segurar_carretel"]; sc.frame_set(0); bpy.context.view_layer.update()
GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
W = car.matrix_world; R = W.to_3x3(); C = W @ Vector((0, 0, 0.049)); L = -(R @ Vector((0, 0, 1))).normalized(); U = (R @ Vector((0, 1, 0))).normalized()
dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); WM = M.matrix_world
MAO = {l: [WM @ me.vertices[i].co for i, n in dono.items() if n.startswith(l + "Hand")] for l in ("Left", "Right")}
M.evaluated_get(dg).to_mesh_clear()
def dados(nome):
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=PASTA_FBX + "\\" + nome + ".fbx")
    novos = [o for o in bpy.data.objects if o not in antes]; m = [o for o in novos if o.type == 'MESH'][0]
    vs = [v.co.copy() for v in m.data.vertices]; fs = [tuple(p.vertices) for p in m.data.polygons]
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    if nome.startswith("Rolinho"):
        c = Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, (min(v.y for v in vs) + max(v.y for v in vs)) / 2, (min(v.z for v in vs) + max(v.z for v in vs)) / 2))
        vs = [v - c for v in vs]
    return vs, fs
def menor(bvh, pts, desloc):
    m = 9.0
    for p in pts:
        r = bvh.find_nearest(p + desloc, 0.2)
        if r[0] is not None: m = min(m, r[3])
    return m
DIRS = [Vector((0.31, 0.52, 0.79)).normalized(), Vector((-0.7, 0.2, -0.68)).normalized(), Vector((0.1, -0.95, 0.3)).normalized()]
def cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(60):
        h = bvh.ray_cast(o, d, 2.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
def penetra(bvh, pts, desloc):
    # vértice dentro da peça: paridade de cruzamentos em 3 direções (todas concordam), só os que estão a < 2 cm
    for p in pts:
        q = p + desloc; r = bvh.find_nearest(q, 0.02)
        if r[0] is not None and all(cruz(bvh, q, d) % 2 == 1 for d in DIRS): return True
    return False
out = {}
for nome, alturas in (("Rolinho_Linha_Nivel1", (0.0, 0.005, 0.010, 0.015, 0.020, 0.025, 0.030)), ("Carretel_Novo", (0.0,))):
    vs, fs = dados(nome)
    for sinal in (1, -1):
        X = L * sinal; Y = U; Z = X.cross(Y)
        for ac in alturas:
            Mp = Matrix.Translation(C + U * ac) @ Matrix((X, Y, Z)).transposed().to_4x4()
            bvh = BVHTree.FromPolygons([Mp @ v for v in vs], fs)
            res = {}
            for l, sgn in (("Left", 1), ("Right", -1)):
                # anda s ao longo de sgn·L (s > 0 = para fora); acha s com menor distância = ALVO e sem penetrar (bissecção)
                a, b = -0.08, 0.08
                for _ in range(40):
                    s = 0.5 * (a + b); d = L * sgn * s
                    ok = not penetra(bvh, MAO[l], d) and menor(bvh, MAO[l], d) >= ALVO
                    if ok: b = s
                    else: a = s
                d = L * sgn * b
                res[l] = (round(b * 1000, 1), round(menor(bvh, MAO[l], d) * 1000, 1))
            out[f"{nome}|X{'+' if sinal > 0 else '-'}|acima{ac*1000:.0f}"] = res
result = out
