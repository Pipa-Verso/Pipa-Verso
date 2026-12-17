# Confere a ação segurar_amarracao: biomecânica (todas as juntas, todos os quadros), torção por junta (kb/torcao),
# contato mão×feixe e dedos×linha NA MALHA, e membro dentro do corpo.
import bpy, sys, math, importlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/animacao")
import biomecanica; importlib.reload(biomecanica)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; MESH = bpy.data.objects["Default"]
ad = G.animation_data; acao = ad.action = bpy.data.actions["segurar_amarracao"]
ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
bio = biomecanica.Biomecanica(G)
ad.action = acao
pior, fora = bio.conferir_acao("segurar_amarracao", passo=1)
print(biomecanica.Biomecanica.resumo(pior, fora))
print("braços:", {k: v for k, v in pior.items() if any(s in k for s in ("ombro", "cotovelo", "punho"))})
print("FORA:", fora[:10])

def tor(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = (G.matrix_world @ G.pose.bones[a].matrix).to_3x3().normalized(); wb = (G.matrix_world @ G.pose.bones[b].matrix).to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
GRP = {gg.index: gg.name for gg in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
pt = {}; cont = {}
import json
PRM = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/loja/poses/amarracao/parametros.json"))
X_DIR, X_ESQ, RAIO = PRM["x_dir"], PRM["x_esq"], PRM["raio"]
def dist_feixe(p):
    q = bpy.data.objects["amarracao_feixe"].matrix_world.inverted() @ p
    x = max(X_DIR, min(X_ESQ, q.x)); r = math.hypot(q.y, q.z)
    if X_DIR <= q.x <= X_ESQ: return r - RAIO, r < RAIO
    return math.sqrt((q.x - x) ** 2 + max(0.0, r - RAIO) ** 2), False
feixe = bpy.data.objects["amarracao_feixe"]; lin = bpy.data.objects["amarracao_linha_esticada"]
TRONCO = ("Hips", "Spine", "Neck", "Head", "LeftShoulder", "RightShoulder", "LeftUpLeg", "RightUpLeg")
for fr in range(0, 60, 5):
    sc.frame_set(fr); bpy.context.view_layer.update()
    for l in ("Left", "Right"):
        for a, b in ((l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), (l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
                     (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), (l + "ForeArmTwist3Bind", l + "Hand")):
            k = l[0] + ":" + a.replace(l, "")[:-4] + ">" + b.replace(l, "").replace("Bind", ""); t = abs(tor(a, b))
            if t > pt.get(k, (0, 0))[0]: pt[k] = (round(t), fr)
    dg = bpy.context.evaluated_depsgraph_get()
    me = MESH.evaluated_get(dg).to_mesh(); Wm = MESH.matrix_world
    V = [Wm @ v.co for v in me.vertices]
    # BVH do feixe e da linha
    def bvh(o):
        e = o.evaluated_get(dg); m = e.to_mesh(); vs = [o.matrix_world @ v.co for v in m.vertices]; fs = [tuple(p.vertices) for p in m.polygons]
        e.to_mesh_clear(); return BVHTree.FromPolygons(vs, fs)
    Bf = bvh(feixe); Bl = bvh(lin)
    ev_l = lin.evaluated_get(dg); PL = [lin.matrix_world @ Vector(pp.co[:3]) for pp in lin.data.splines[0].points]
    SEGL = list(zip(PL[:-1], PL[1:]))
    # tronco (para membro dentro do corpo)
    tro = set(i for i, d in enumerate(DONO) if d.startswith(TRONCO))
    fs_t = [tuple(p.vertices) for p in me.polygons if all(i in tro for i in p.vertices)]
    Bt = BVHTree.FromPolygons(V, fs_t)
    def lado_dentro(B, p):
        loc, n, i, d = B.find_nearest(p)
        if loc is None: return 9, False
        return d, (p - loc).dot(n) < 0
    for l in ("Left", "Right"):
        dedos = {}
        dentro_f = 0; dentro_l = 0; dentro_t = 0
        for i, d in enumerate(DONO):
            if not d.startswith(l + "Hand") and not d.startswith((l + "ForeArm", l + "Arm")): continue
            p = V[i]
            if d.startswith(l + "Hand"):
                df, inn = dist_feixe(p)
                if inn and df < 0.01: dentro_f += 1
                dl = min(((p - a_).cross(b_ - a_).length / max((b_ - a_).length, 1e-9)) if 0 <= (p - a_).dot(b_ - a_) <= (b_ - a_).length_squared else min((p - a_).length, (p - b_).length) for a_, b_ in SEGL) - 0.00055
                if dl < 0: dentro_l += 1
                nome = d.replace(l + "Hand", "")[:-1] or "Palma"
                k = (min(df, dl))
                if k < dedos.get(nome, 9): dedos[nome] = k
            dtr, intr = lado_dentro(Bt, p)
            if intr and dtr < 0.02 and "ArmTwist1" not in d: dentro_t += 1      # axila (ArmTwist1) dobra a pele já no repouso/nas aprovadas
        c = cont.setdefault(l, {"feixe_dentro": 0, "linha_dentro": 0, "corpo_dentro": 0, "dedos_mm": {}})
        c["feixe_dentro"] = max(c["feixe_dentro"], dentro_f); c["linha_dentro"] = max(c["linha_dentro"], dentro_l); c["corpo_dentro"] = max(c["corpo_dentro"], dentro_t)
        for k, v in dedos.items(): c["dedos_mm"][k] = round(max(c["dedos_mm"].get(k, 0), v * 1000), 1)
    MESH.evaluated_get(dg).to_mesh_clear()
sc.frame_set(0)
print("torção por junta (≤36°):", pt)
for l, c in cont.items(): print(l, c)
