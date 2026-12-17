# Mede no Chevette/ônibus ANTIGOS (aprovados) a relação do motorista com o carro: centro do aro x quadril, assento
# embaixo do quadril, encosto atrás, assoalho embaixo dos calcanhares — para reaplicar nos carros novos.
import bpy, json, math
import numpy as np, bmesh
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))
escondidos = [o for o in G.children_recursive if not o.hide_get()] + [G]
for o in escondidos: o.hide_set(True)
def aro(nome_obj):
    ov = bpy.data.objects[nome_obj]; Mv = ov.matrix_world
    bm = bmesh.new(); bm.from_mesh(ov.data); bm.verts.ensure_lookup_table(); vis = set(); ilhas = []
    for v in bm.verts:
        if v.index in vis: continue
        p = [v]; vis.add(v.index); ps = []
        while p:
            a = p.pop(); ps.append(tuple(Mv @ a.co))
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); p.append(b)
        if len(ps) >= 30: ilhas.append(np.array(ps))
    bm.free()
    melhor = None
    for Pi in ilhas:
        ci = Pi.mean(axis=0); _, S, Vt = np.linalg.svd(Pi - ci); n = Vt[2]
        rp = np.linalg.norm((Pi - ci) - np.outer((Pi - ci) @ n, n), axis=1)
        if S[2] / max(S[0], 1e-6) < 0.25 and np.percentile(rp, 5) > 0.6 * rp.max() and 0.25 < 2 * rp.max() < 0.6 and (melhor is None or rp.max() > melhor[0]):
            melhor = (rp.max(), Pi, Vt[2])
    Pa = melhor[1] if melhor else max(ilhas, key=len)
    ca = Pa.mean(axis=0); _, _, Vt = np.linalg.svd(Pa - ca); n = Vector(Vt[2]).normalized()
    if n.y < 0: n = -n
    return Vector(ca) - O, n, float(melhor[0]) if melhor else 0
dg = bpy.context.evaluated_depsgraph_get()
def raio(p, d):
    ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, O + p, d)
    return (loc - O, ob.name) if ok else (None, None)
res = {}
for carro in ("Chevette", "Onibus"):
    col = bpy.data.collections["Mot_" + carro]; col.hide_viewport = False
    for c2 in ("Fusca", "Chevette", "Kia", "Onibus"):
        if c2 != carro: bpy.data.collections["Mot_" + c2].hide_viewport = True
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    m = C[carro]; q = Vector(m["quadril"])
    cv, n, r = aro(m["volante"])
    assento, oa = raio(q + Vector((0, 0, 0.25)), Vector((0, 0, -1)))
    encosto, oe = raio(q + Vector((0, 0, 0.15)), Vector((0, 1, 0)))
    pisos = {}
    for k in ("pe_dir", "pe_esq"):
        cal = Vector(m[k]["calcanhar"]); hit, ob = raio(cal + Vector((0, 0, 0.3)), Vector((0, 0, -1)))
        pisos[k] = (round(hit.z, 3), ob) if hit else None
    res[carro] = {"aro_centro": [round(x, 3) for x in cv], "aro_normal": [round(x, 3) for x in n], "aro_raio": round(r, 3),
                  "quadril": list(q), "quadril_menos_aro": [round(x, 3) for x in (q - cv)],
                  "assento_z": round(assento.z, 3) if assento else None, "assento_obj": oa,
                  "quadril_acima_assento": round(q.z - assento.z, 3) if assento else None,
                  "encosto_y": round(encosto.y, 3) if encosto else None, "encosto_obj": oe,
                  "quadril_ate_encosto": round(encosto.y - q.y, 3) if encosto else None, "pisos": pisos}
    print(carro, json.dumps(res[carro], ensure_ascii=False))
for o in escondidos: o.hide_set(False)
json.dump(res, open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\medidas_antigas.json", "w"), indent=1)
