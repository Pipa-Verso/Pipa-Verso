ACAO = "pedalar_sentado_bmx"
# Confere a LEI "nenhum membro entra no corpo" numa ação inteira: para cada quadro, cada membro (mão/antebraço/braço e
# pé/canela/coxa de cada lado) é testado contra o resto do corpo + rosto (unified-face). Dentro = normal da face mais
# próxima E paridade de raios (5 de 6 direções batem primeiro numa face por dentro). Pele das juntas do ombro e do
# quadril (onde o membro nasce) fica de fora. Uso: ACAO = "chute" (global) e roda pela fila do Blender.
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "chute")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]
MESH = bpy.data.objects["Default"]; ROSTO = bpy.data.objects.get("unified-face")
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
MEMBROS = {}
for l in ("Left", "Right"):
    MEMBROS[l + "Braco"] = ((l + "Hand", l + "ForeArm", l + "Arm"), (l + "Shoulder",), l + "Arm", 0.10)
    MEMBROS[l + "Perna"] = ((l + "Foot", l + "ToeBase", l + "Leg", l + "UpLeg"), (), l + "UpLeg", 0.12)
def P(b): return G.matrix_world @ G.pose.bones[b].head
f0, f1 = map(int, bpy.data.actions[ACAO].frame_range)
pior_total = {}
linhas = []
for fr in range(f0, f1 + 1):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world; vs = [W @ v.co for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons]
    MESH.evaluated_get(dg).to_mesh_clear()
    fv, fp = [], []
    if ROSTO:
        mr = ROSTO.evaluated_get(dg).to_mesh(); Wr = ROSTO.matrix_world
        fv = [Wr @ v.co for v in mr.vertices]; fp = [tuple(p.vertices) for p in mr.polygons]; ROSTO.evaluated_get(dg).to_mesh_clear()
    lin = []
    for nome, (partes, extra, junta, raio) in MEMBROS.items():
        jt = P(junta); excl = partes + extra
        tris = [p for p in polys if not any(DONO[i].startswith(excl) or (vs[i] - jt).length < raio - 0.01 for i in p)]
        base = len(vs); arv = BVHTree.FromPolygons(vs + fv, tris + [tuple(base + i for i in p) for p in fp])
        pior = 0.0; onde = ""
        for i, d in enumerate(DONO):
            if not d.startswith(partes): continue
            v = vs[i]
            if (v - jt).length < raio: continue
            loc, nrm, idx, dist = arv.find_nearest(v)
            if loc is None or (v - loc).dot(nrm) >= 0: continue
            n = 0
            for dd in DIRS:
                h = arv.ray_cast(v + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: n += 1
            if n >= 5 and dist > pior:
                pior = dist; tri = (tris + [tuple(base + i for i in p) for p in fp])[idx]
                onde = d + '>' + ('rosto' if tri[0] >= base else DONO[tri[0]]) + f'@{(v - jt).length*100:.0f}cm'
        if pior > 0.0005: lin.append(f"{nome}:{pior*100:.1f}cm({onde})")
        pior_total[nome] = max(pior_total.get(nome, 0.0), pior)
    linhas.append(f"{fr:3d} " + (" ".join(lin) if lin else "ok"))
print("\n".join(linhas))
print("PIOR (cm):", {k: round(v * 100, 1) for k, v in pior_total.items()})
