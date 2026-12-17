# Separa as rodas de cada veículo em objetos próprios (Roda_DE/DD/TE/TD), com origem no centro do eixo de giro (eixo X local).
# Centro de cada roda = centro das ilhas do PNEU; entra na roda toda ilha que cabe inteira no cilindro do pneu
# (raio do pneu + 1 cm, largura do pneu + folga): aro, calota, disco/tambor de freio. Caixa de roda/para-lama (maiores) ficam.
import bpy, bmesh, collections, json
from mathutils import Vector, Matrix
CONF = {   # veículo: (malhas de pneu, malhas fora, folga lateral m)
    "Fusca": (["F_Object_51"], [], 0.12),
    "Chevette": (["Pneu_D_Front_Pneu_0", "Pneu_E_Front_Pneu_0", "Pneu_D_Back_Pneu_0", "Pneu_E_Back_Pneu_0"], ["PastilhaDeFreio"], 0.12),
    "Kia": (["CAR_Bestune_B70_mat_74_0", "CAR_Bestune_B70_mat_74_0.001"], [], 0.12),
    "Onibus": (["Object_5"], [], 0.15),
}
def ilhas_faces(bm):
    bm.faces.ensure_lookup_table(); vis = set(); out = []
    for f in bm.faces:
        if f.index in vis: continue
        pilha = [f]; vis.add(f.index); fs = []
        while pilha:
            a = pilha.pop(); fs.append(a)
            for e in a.edges:
                for b in e.link_faces:
                    if b.index not in vis: vis.add(b.index); pilha.append(b)
        out.append(fs)
    return out
info = {}
for veic, (pneus, fora, folga) in CONF.items():
    col = bpy.data.collections[veic]
    for o in [o for o in col.all_objects if o.name.startswith("Roda_")]: bpy.data.objects.remove(o)
    # 1) rodas a partir das ilhas de pneu: agrupa por lado (x) e eixo (y)
    pts = []
    for n in pneus:
        o = bpy.data.objects[n]; bm = bmesh.new(); bm.from_mesh(o.data)
        for fs in ilhas_faces(bm):
            vs = {v for f in fs for v in f.verts}; cs = [v.co for v in vs]
            mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
            if max(mx.y - mn.y, mx.z - mn.z) > 0.3: pts.append(((mn + mx) / 2, mn, mx))
        bm.free()
    x0 = sum(p[0].x for p in pts) / len(pts)
    grupos = collections.defaultdict(list)
    for c, mn, mx in pts:
        grupos[("D" if c.x > x0 else "E", "D" if c.y > 0 else "T")].append((c, mn, mx))
    rodas = {}
    for (lado, eixo), l in grupos.items():
        mn = Vector([min(p[1][k] for p in l) for k in range(3)]); mx = Vector([max(p[2][k] for p in l) for k in range(3)])
        rodas[f"Roda_{eixo}{lado}"] = {"c": (mn + mx) / 2, "R": max(mx.y - mn.y, mx.z - mn.z) / 2, "x0": mn.x - folga, "x1": mx.x + folga}
    # 2) recolhe as ilhas de todas as malhas que cabem no cilindro de alguma roda
    bms = {k: bmesh.new() for k in rodas}; mats = {k: [] for k in rodas}; tiradas = collections.Counter()
    for o in list(col.all_objects):
        if o.type != 'MESH' or o.name.startswith("Roda_") or any(f_ in o.name for f_ in fora): continue
        bm = bmesh.new(); bm.from_mesh(o.data); apagar = []
        for fs in ilhas_faces(bm):
            vs = list({v for f in fs for v in f.verts})
            for k, r in rodas.items():
                c = r["c"]
                if all(r["x0"] <= v.co.x <= r["x1"] and ((v.co.y - c.y) ** 2 + (v.co.z - c.z) ** 2) ** 0.5 <= r["R"] + 0.01 for v in vs):
                    # copia as faces para a roda (com o material)
                    dst = bms[k]; mp = {}
                    uv_src = bm.loops.layers.uv.active; uv_dst = dst.loops.layers.uv.verify()
                    for v in vs: mp[v] = dst.verts.new(v.co - c)
                    for f in fs:
                        m = o.data.materials[f.material_index] if o.data.materials else None
                        if m not in mats[k]: mats[k].append(m)
                        try:
                            nf = dst.faces.new([mp[v] for v in f.verts]); nf.material_index = mats[k].index(m); nf.smooth = f.smooth
                            if uv_src is not None:
                                for la, lb in zip(f.loops, nf.loops): lb[uv_dst].uv = la[uv_src].uv
                        except ValueError: pass
                    apagar += fs; tiradas[(o.name, k)] += len(fs); break
        if apagar:
            # UV: copia por loop antes de apagar
            bmesh.ops.delete(bm, geom=list(set(apagar)), context='FACES')
            bm.to_mesh(o.data); o.data.update()
        bm.free()
    for k, r in rodas.items():
        me = bpy.data.meshes.new(f"{veic}_{k}"); bms[k].to_mesh(me); bms[k].free()
        for m in mats[k]: me.materials.append(m)
        ob = bpy.data.objects.new(k, me); col.objects.link(ob); ob.location = r["c"]
        ob["raio"] = round(r["R"], 4); ob.name = f"{veic}_{k}"
        print(veic, k, "centro", tuple(round(v, 3) for v in r["c"]), "raio %.3f" % r["R"], "faces", len(me.polygons))
    info[veic] = {k: {"centro": list(r["c"]), "raio": r["R"]} for k, r in rodas.items()}
    print("   peças tiradas:", {f"{a[:20]}>{b}": n for (a, b), n in list(tiradas.items())[:10]})
json.dump(info, open(r"D:\Pipa Verse\Pipa-Verse\tools\carros\rodas.json", "w"), indent=1)
bpy.ops.wm.save_mainfile()
