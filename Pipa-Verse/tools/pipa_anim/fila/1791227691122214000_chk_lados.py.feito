QUADROS = list(range(0, 60, 3)); TRONCO = ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftUpLeg", "RightUpLeg"); EXTRAS = ["unified-face"]
# Colisão na MALHA (05/10/2026, "cuidado com membro entrando dentro do próprio corpo"):
# em cada quadro, cada vértice de braço/mão (osso dominante) é testado contra a superfície do tronco+coxas
# (BVH só das faces do tronco) e contra a malha do objeto segurado (OBJ). Distância com sinal pela normal:
# negativo = dentro. Imprime o pior quadro e a menor folga.
import bpy, re
from mathutils.bvhtree import BVHTree
QUADROS = globals().get("QUADROS", list(range(bpy.context.scene.frame_start, bpy.context.scene.frame_end + 1)))
OBJ = globals().get("OBJ", "carretel_manivela")
CORPO = bpy.data.objects["Default"]
TRONCO = globals().get("TRONCO", ("Hips", "Spine", "Spine1", "Spine2", "Neck", "LeftUpLeg", "RightUpLeg"))
# antebraço e mão (o braço de cima encosta no tronco na axila de qualquer jeito)
def membro(n): return any(n.startswith(l + p) for l in ("Left", "Right") for p in ("ForeArm", "Hand"))
nomes = {g.index: re.sub(r"Twist\d", "", g.name.replace("Bind", "")) for g in CORPO.vertex_groups}
dom = {}
for v in CORPO.data.vertices:
    if v.groups:
        gmax = max(v.groups, key=lambda x: x.weight); dom[v.index] = nomes[gmax.group]
tronco_v = {i for i, n in dom.items() if n in TRONCO}
membro_v = [i for i, n in dom.items() if membro(n)]
faces = [p.index for p in CORPO.data.polygons if all(i in tronco_v for i in p.vertices)]
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
pior = {k: (9, None, None) for k in ["corpo", "obj"] + list(globals().get("EXTRAS", []))}
for fr in QUADROS:
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    vw = [M @ v.co for v in me.vertices]
    bvh = BVHTree.FromPolygons(vw, [tuple(me.polygons[i].vertices) for i in faces])
    alvos = [("corpo", bvh)]
    for nome_o in ([OBJ] + list(globals().get("EXTRAS", []))):
        ob = bpy.data.objects.get(nome_o)
        if ob and ob.visible_get():
            eo = ob.evaluated_get(dg); mo = eo.to_mesh()
            alvos.append(("obj" if nome_o == OBJ else nome_o, BVHTree.FromPolygons([ob.matrix_world @ v.co for v in mo.vertices], [tuple(p.vertices) for p in mo.polygons])))
            eo.to_mesh_clear()
    for nome, b in alvos:
        menor = (9, None)
        for i in membro_v:
            p = vw[i]; r = b.find_nearest(p, 0.10)
            if r[0] is None: continue
            s = (p - r[0]).dot(r[1])
            d = r[3] if s >= 0 else -r[3]
            if d < menor[0]: menor = (d, dom[i])
        if menor[0] < pior[nome][0]: pior[nome] = (menor[0], fr, menor[1])
        if menor[0] < 0: print(f"q{fr:02d} {nome}: DENTRO {menor[0]*1000:.1f} mm ({menor[1]})")
    ev.to_mesh_clear()
for k, (d, fr, osso) in pior.items():
    print(f"pior {k}: {d*1000:.1f} mm no quadro {fr} ({osso})")
