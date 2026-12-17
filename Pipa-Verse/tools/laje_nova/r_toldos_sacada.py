# 05/10/2026 (Eduardo: "toldo em cima de toldo, tudo bugado"): nas lojas, o toldo encostava na laje da sacada do
# 1º andar (topo 2,90 m x laje 2,88 m) e a placa da loja (2,98–3,60 m) atravessava a sacada.
# Correção no arquivo, sem regerar os prédios: toldo desce para 2,72 m na parede / 2,45 m na ponta (sanefa até 2,17 m),
# e a placa sai das lojas que têm sacada logo acima. O gerador (ln_predios.py) foi ajustado igual.
import bpy, bmesh
from mathutils import Vector
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
def raiz(o):
    while o.parent: o = o.parent
    return o
for t in [o for o in bpy.data.objects if o.name.endswith("_Toldo")]:
    me = t.data; mw = t.matrix_world
    zs = [(mw @ v.co).z for v in me.vertices]; ztopo = max(zs); zb = ztopo - 2.9
    if abs(ztopo - (zb + 2.9)) > 1e-3: continue
    # parede = vértices no topo; ponta = 0,4 abaixo; sanefa = 0,68 abaixo
    for v in me.vertices:
        z = (mw @ v.co).z - zb
        if abs(z - 2.9) < 0.01: dz = 2.72 - 2.9
        elif abs(z - 2.5) < 0.01: dz = 2.45 - 2.5
        elif abs(z - 2.22) < 0.01: dz = 2.17 - 2.22
        else: continue
        v.co.z += dz / mw.to_scale().z
    me.update()
    # sacada logo acima do toldo? (laje com face para baixo a até 0,5 m acima do topo novo, dentro de 1 m da parede)
    ws = [mw @ v.co for v in me.vertices if abs((mw @ v.co).z - (zb + 2.72)) < 0.01]
    pre = raiz(t); sacada = False
    for p in ws:
        ok, loc, n, i, ob, m2 = sc.ray_cast(dg, p + Vector((0, 0, 0.02)), Vector((0, 0, 1)), distance=0.6)
        if ok and raiz(ob) == pre and n.z < -0.5: sacada = True; break
    corpo = next((c for c in pre.children if c.name.endswith("_Corpo")), None)
    tirou = 0
    if sacada and corpo:
        idx = [k for k, m in enumerate(corpo.data.materials) if m and m.name.startswith("LN_Placa_")]
        if idx:
            bm = bmesh.new(); bm.from_mesh(corpo.data)
            fs = [f for f in bm.faces if f.material_index in idx]
            tirou = len(fs)
            bmesh.ops.delete(bm, geom=fs, context='FACES')
            bm.to_mesh(corpo.data); bm.free(); corpo.data.update()
    print(t.name, "zb", round(zb, 2), "sacada acima:", sacada, "faces de placa removidas:", tirou)
