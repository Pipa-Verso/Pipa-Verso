import bpy
bpy.context.scene.frame_set(1)
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
# Peças móveis do carro (06/10/2026): pedais (acelerador, freio, embreagem) e alavanca de câmbio viram objetos próprios,
# com a origem no ponto de giro (pedal: topo da haste, gira em X; alavanca: base na coifa, gira em X e Y), filhos da raiz
# Veiculo_<carro>. Seleção por ilhas (partes soltas) cujo centro da caixa bate com os da lista (±7 mm). Vale para o arquivo
# aberto (motorista_genies.blend: coleção Mot_<carro>; carros_animados.blend: coleção <carro>).
import bpy, bmesh, json
import numpy as np
from mathutils import Vector, Matrix
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
CFG = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\pecas_moveis.json", encoding="utf-8"))[CARRO]
col = bpy.data.collections.get("Mot_" + CARRO) or bpy.data.collections[CARRO]
raiz = next(o for o in col.objects if o.name.startswith("Veiculo_"))
# referencial do carro: raiz na posição de repouso (origem do avatar no arquivo do motorista; 0 no carros_animados)
R = raiz.matrix_world.copy()
for peca, dados in CFG.items():
    if peca.startswith("_"): continue
    nome = f"{CARRO}_{peca}"
    velho = bpy.data.objects.get(nome)
    if velho and len(velho.data.polygons): print(nome, "já separada"); continue
    if velho: bpy.data.objects.remove(velho)
    todas = dados["ilhas"] == "todas"                                   # peça já vem como malha própria (ônibus novo)
    alvos = [] if todas else [Vector(c) for c in dados["ilhas"]]; achadas = 0
    bm_novo = bmesh.new(); mats = []; uvn = bm_novo.loops.layers.uv.verify()
    malhas = dados["malha"] if isinstance(dados["malha"], list) else [dados["malha"]]
    for o in [o for o in col.all_objects if o.type == 'MESH' and o.data.polygons and o.name in malhas]:
        M = o.matrix_world; Rinv = R.inverted()
        bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); uv = bm.loops.layers.uv.active
        vis = set(); apagar = []
        for f in bm.faces:
            if f.index in vis: continue
            pilha = [f]; vis.add(f.index); fs = []
            while pilha:
                a = pilha.pop(); fs.append(a)
                for e in a.edges:
                    for b in e.link_faces:
                        if b.index not in vis: vis.add(b.index); pilha.append(b)
            vs = list({v for f in fs for v in f.verts}); P = np.array([tuple(Rinv @ (M @ v.co)) for v in vs])
            c = Vector((P.min(axis=0) + P.max(axis=0)) / 2)
            if not todas and not any((c - a).length < 0.007 for a in alvos): continue
            achadas += 1; mp = {}
            for v in vs: mp[v] = bm_novo.verts.new(Rinv @ (M @ v.co) - Vector(dados["pivo"]))
            for f in fs:
                m = o.data.materials[f.material_index] if o.data.materials else None
                if m not in mats: mats.append(m)
                try:
                    nf = bm_novo.faces.new([mp[v] for v in f.verts]); nf.material_index = mats.index(m); nf.smooth = f.smooth
                    if uv is not None:
                        for la, lb in zip(f.loops, nf.loops): lb[uvn].uv = la[uv].uv
                except ValueError: pass
            apagar += fs
        if apagar:
            bmesh.ops.delete(bm, geom=list(set(apagar)), context='FACES'); bm.to_mesh(o.data); o.data.update()
        bm.free()
    me = bpy.data.meshes.new(nome); bm_novo.to_mesh(me); bm_novo.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
    ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4); ob.location = Vector(dados["pivo"])
    ob.rotation_mode = 'XYZ'; ob["eixo"] = dados.get("eixo", "X")
    # sentido de "pisar": o que leva a parte de baixo da sapata para a FRENTE do carro (+Y local da raiz)
    if peca.startswith("Pedal"):
        vs = [v.co for v in me.vertices]
        cb = sum(vs, Vector()) / len(vs); avanco = (Matrix.Rotation(0.17, 3, 'X') @ cb).y - cb.y
        ob["sinal"] = 1.0 if avanco > 0 else -1.0
    print(nome, "ilhas", achadas, "de", len(alvos), "faces", len(me.polygons), "pivô", dados["pivo"])
bpy.ops.wm.save_mainfile()
