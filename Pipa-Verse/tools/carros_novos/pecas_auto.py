# Peças móveis dos carros sem marca (16/10/2026): pedais e alavanca viram objetos <Nome>_Pedal_Acel/_Freio/_Embr e
# <Nome>_Alavanca, filhos da raiz, origem no ponto de giro (como tools/motorista/separar_pecas.py). Achadas pela posição em
# relação ao volante (referencial da raiz: frente +Y, motorista em -X):
#   pedais = grupos de ilhas pequenas no assoalho à frente do volante, separados por x (de fora p/ dentro: embreagem, freio,
#            acelerador); giro numa dobradiça 15 cm à frente e 20 cm acima da sapata (pedal pendurado), em X
#   alavanca = haste fina + bola no console (|x| < 9 cm), sem a coifa; giro na base da haste, em X e Y
import bpy, bmesh, json, os
from mathutils import Vector, Matrix
NOMES = globals().get("NOMES", ["Chevette"])
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos"
REL = os.path.join(D, "pecas_novos.json")
rel = json.load(open(REL)) if os.path.exists(REL) else {}

def ilhas_de(o, Ri):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
    M = Ri @ o.matrix_world; vis = set(); res = []
    for f in bm.faces:
        if f.index in vis: continue
        p = [f]; vis.add(f.index); fs = []
        while p:
            a = p.pop(); fs.append(a)
            for e in a.edges:
                for b in e.link_faces:
                    if b.index not in vis: vis.add(b.index); p.append(b)
        cs = [M @ v.co for v in {v for ff in fs for v in ff.verts}]
        mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        res.append({"faces": [ff.index for ff in fs], "mn": mn, "mx": mx, "c": (mn + mx) / 2, "t": mx - mn})
    bm.free()
    return res

def separar(o, ilhas, nome, pivo, raiz):
    """copia as ilhas (achadas de novo pelo centro: cada separação muda os índices das faces) de o para um objeto novo com
    origem no pivô (referencial da raiz) e apaga do original"""
    Ri = raiz.matrix_world.inverted(); M = Ri @ o.matrix_world
    atuais = ilhas_de(o, Ri)
    faces = [f for il in ilhas for a in atuais if (a["c"] - il["c"]).length < 0.002 and (a["t"] - il["t"]).length < 0.002 for f in a["faces"]]
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); uv = bm.loops.layers.uv.active
    novo = bmesh.new(); uvn = novo.loops.layers.uv.verify(); mp = {}; mats = []
    sel = [bm.faces[i] for i in faces]
    for f in sel:
        for v in f.verts:
            if v not in mp: mp[v] = novo.verts.new(M @ v.co - pivo)
    for f in sel:
        m = o.data.materials[f.material_index]
        if m not in mats: mats.append(m)
        try:
            nf = novo.faces.new([mp[v] for v in f.verts]); nf.material_index = mats.index(m); nf.smooth = f.smooth
            if uv is not None:
                for la, lb in zip(f.loops, nf.loops): lb[uvn].uv = la[uv].uv
        except ValueError: pass
    bmesh.ops.delete(bm, geom=sel, context="FACES"); bm.to_mesh(o.data); o.data.update(); bm.free()
    me = bpy.data.meshes.new(nome); novo.to_mesh(me); novo.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(nome, me); raiz.users_collection[0].objects.link(ob)
    ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4); ob.location = pivo; ob.rotation_mode = "XYZ"
    return ob

for nome in NOMES:
    raiz = bpy.data.objects["Veiculo_" + nome]; Ri = raiz.matrix_world.inverted()
    if bpy.data.objects.get(nome + "_Pedal_Acel"): print(nome, "já separado"); continue
    vol = bpy.data.objects[nome + "_Volante"]
    vs = [Ri @ (vol.matrix_world @ p.co) for p in vol.data.vertices]; lc = sum(vs, Vector()) / len(vs)
    interior = [o for o in raiz.children_recursive if o.type == "MESH" and "interior" in o.name.lower()]
    cand = []
    for o in interior:
        for il in ilhas_de(o, Ri):
            il["obj"] = o; cand.append(il)
    # ---- pedais
    pe = [i for i in cand if (lc.x - 0.40 < i["c"].x < lc.x + 0.28) and (lc.y + 0.30 < i["c"].y < lc.y + 0.75)
          and (0.15 < i["c"].z < min(0.62, lc.z - 0.2)) and max(i["t"]) < 0.13]
    grupos = []
    for i in sorted(pe, key=lambda i: i["c"].x):
        g = next((g for g in grupos if abs(g["x"] - i["c"].x) < 0.035 and abs(g["y"] - i["c"].y) < 0.06), None)
        if g: g["il"].append(i); g["x"] = sum(j["c"].x for j in g["il"]) / len(g["il"])
        else: grupos.append({"x": i["c"].x, "y": i["c"].y, "il": [i]})
    grupos = [g for g in grupos if len(g["il"]) >= 3 or sum(max(i["t"]) for i in g["il"]) > 0.09]   # sapata inteira, não parafuso solto
    grupos.sort(key=lambda g: g["x"])                     # de fora (embreagem, -X) para dentro (acelerador)
    if len(grupos) > 3:                                    # fica com os 3 mais perto do eixo do volante
        grupos = sorted(sorted(grupos, key=lambda g: abs(g["x"] - lc.x))[:3], key=lambda g: g["x"])
    papeis = {3: ["Pedal_Embr", "Pedal_Freio", "Pedal_Acel"], 2: ["Pedal_Freio", "Pedal_Acel"]}.get(len(grupos))
    info = {"volante": [round(x, 3) for x in lc]}
    if not papeis:
        print(nome, "PEDAIS NÃO ACHADOS:", len(grupos), "grupos"); rel[nome] = info; continue
    for g, papel in zip(grupos, papeis):
        o = g["il"][0]["obj"]
        mn = Vector((min(i["mn"].x for i in g["il"]), min(i["mn"].y for i in g["il"]), min(i["mn"].z for i in g["il"])))
        mx = Vector((max(i["mx"].x for i in g["il"]), max(i["mx"].y for i in g["il"]), max(i["mx"].z for i in g["il"])))
        c = (mn + mx) / 2
        pivo = Vector((c.x, mx.y + 0.15, mx.z + 0.20))
        ob = separar(o, [i for i in g["il"] if i["obj"] == o], f"{nome}_{papel}", pivo, raiz)
        ob["eixo"] = "X"
        cw = sum((ob.location + v.co for v in ob.data.vertices), Vector()) / max(1, len(ob.data.vertices))
        assert (cw - c).length < 0.05, f"{nome} {papel}: peça separada fora do lugar ({(cw - c).length:.3f} m)"
        cb = sum((v.co for v in ob.data.vertices), Vector()) / len(ob.data.vertices)
        ob["sinal"] = 1.0 if (Matrix.Rotation(0.17, 3, "X") @ cb).y - cb.y > 0 else -1.0
        info[papel] = {"sapata": [round(x, 3) for x in c], "tam": [round(x, 3) for x in (mx - mn)], "pivo": [round(x, 3) for x in pivo], "ilhas": len(g["il"])}
        cand = [i for i in cand if i not in g["il"]]
    # ---- alavanca: haste fina e alta + bola logo acima (sem a coifa larga)
    cons = [i for i in cand if abs(i["c"].x) < 0.09 and (lc.y - 0.45 < i["c"].y < lc.y + 0.45) and (0.3 < i["c"].z < lc.z)]
    haste = [i for i in cons if i["t"].z > 0.08 and max(i["t"].x, i["t"].y) < 0.05]
    if haste:
        h = max(haste, key=lambda i: i["t"].z)
        bolas = [i for i in cons if i is not h and abs(i["c"].x - h["c"].x) < 0.03 and abs(i["c"].y - h["c"].y) < 0.04
                 and h["mx"].z - 0.03 < i["c"].z < h["mx"].z + 0.06 and max(i["t"]) < 0.07]
        partes = [h] + bolas
        o = h["obj"]; pivo = Vector((h["c"].x, h["c"].y, h["mn"].z))
        ob = separar(o, [i for i in partes if i["obj"] == o], f"{nome}_Alavanca", pivo, raiz)
        ob["eixo"] = "XY"
        info["Alavanca"] = {"pivo": [round(x, 3) for x in pivo], "altura": round(max(i["mx"].z for i in partes) - h["mn"].z, 3), "partes": len(partes)}
    else:
        print(nome, "ALAVANCA NÃO ACHADA")
    rel[nome] = info
    print(nome, json.dumps(info))
json.dump(rel, open(REL, "w"), indent=1)
bpy.ops.wm.save_mainfile()
