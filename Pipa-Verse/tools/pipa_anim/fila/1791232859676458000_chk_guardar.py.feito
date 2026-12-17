import math
# pegar_pipa: (1) corpo (fora as mãos) x pipa inteira: nada a menos de 1 cm; (2) mão x seda: nenhum vértice da mão
# passa para cima da seda; (3) punho: ângulo antebraço x mão.
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; C = bpy.data.objects["Default"]; R = bpy.data.objects.get("unified-face"); K = bpy.data.objects["pipa_guardar"]; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["guardar_pipa"]
nomes = {g.index: g.name for g in C.vertex_groups}
dono = [nomes[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
mao = [i for i, n in enumerate(dono) if "Hand" in n]; resto = [i for i, n in enumerate(dono) if "Hand" not in n]
pior_c = (9, None, None); pior_m = (-9, None)
for fr in range(0, 45):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    mk = K.evaluated_get(dg).to_mesh(); Wk = K.matrix_world
    kv = [Wk @ v.co for v in mk.vertices]
    tudo = BVHTree.FromPolygons(kv, [tuple(p.vertices) for p in mk.polygons])
    sedal = BVHTree.FromPolygons([v.co.copy() for v in mk.vertices], [tuple(p.vertices) for p in mk.polygons if p.material_index == 0])
    K.evaluated_get(dg).to_mesh_clear()
    mc = C.evaluated_get(dg).to_mesh(); M = C.matrix_world; vw = [M @ v.co for v in mc.vertices]; C.evaluated_get(dg).to_mesh_clear()
    pts = [(vw[i], dono[i]) for i in resto]
    if R:
        mr = R.evaluated_get(dg).to_mesh(); pts += [(R.matrix_world @ v.co, "rosto") for v in mr.vertices]; R.evaluated_get(dg).to_mesh_clear()
    perto = (9, None)
    for p, n in pts:
        r = tudo.find_nearest(p, 0.05)
        if r[0] is not None and r[3] < perto[0]: perto = (r[3], n)
    if perto[0] < pior_c[0]: pior_c = (perto[0], fr, perto[1])
    inv = Wk.inverted(); fura = 0; alto = -9
    for i in mao:
        q = inv @ vw[i]
        if abs(q.z) > 0.06: continue
        h = sedal.ray_cast(Vector((q.x, q.y, 1.0)), Vector((0, 0, -1)))
        if h[0] is None: continue
        alto = max(alto, q.z - h[0].z)
        if q.z > h[0].z: fura += 1
    if alto > pior_m[0]: pior_m = (alto, fr)
    pb = G.pose.bones; Wg = G.matrix_world
    pun = []
    for l in ("Left", "Right"):
        ante = (Wg @ pb[l + "Hand"].head - Wg @ pb[l + "ForeArm"].head).normalized()
        dd = (Wg @ pb[l + "HandMiddle1"].head - Wg @ pb[l + "Hand"].head).normalized()
        pun.append(round(math.degrees(ante.angle(dd))) if False else round(ante.angle(dd) * 57.2958))
    if fr % 2 == 0 or perto[0] < 0.01 or fura:
        print(f"{fr:2d} corpo-pipa {perto[0]*1000:6.1f} mm ({perto[1]}) | mão acima da seda: {fura} ({alto*1000:.1f} mm) | punho E {pun[0]}° D {pun[1]}°")
print("PIOR corpo-pipa", round(pior_c[0] * 1000, 1), "mm no quadro", pior_c[1], pior_c[2], "| PIOR mão-seda", round(pior_m[0] * 1000, 1), "mm no quadro", pior_m[1])
