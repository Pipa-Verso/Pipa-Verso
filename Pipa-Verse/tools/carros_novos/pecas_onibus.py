# Ônibus genérico: separa o volante (aro + cubo + raios do Object_23) em Onibus_Volante e MODELA pedais e alavanca (o modelo
# não tem): sapatas de borracha 8 x 11 cm penduradas por haste (giro 22 cm acima), alavanca de 38 cm com bola, à direita do
# banco. Mesma convenção dos carros (pecas_auto.py): filhos da raiz, origem no giro, "eixo"/"sinal".
import bpy, bmesh, json, os, math
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_Onibus"]; R = raiz.matrix_world; Ri = R.inverted()
col = raiz.users_collection[0]
CV = Vector((-0.68, 5.03, 1.46)); NV = Vector((0, -0.37, 0.93)).normalized()
# ---- volante
if not bpy.data.objects.get("Onibus_Volante"):
    o = bpy.data.objects["Object_23"]
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); M = Ri @ o.matrix_world; vis = set(); sel = []
    for f in bm.faces:
        if f.index in vis: continue
        p = [f]; vis.add(f.index); fs = []
        while p:
            a = p.pop(); fs.append(a)
            for e in a.edges:
                for b in e.link_faces:
                    if b.index not in vis: vis.add(b.index); p.append(b)
        cs = [M @ v.co for v in {v for ff in fs for v in ff.verts}]
        if all((c - CV).length < 0.32 and abs((c - CV).dot(NV)) < 0.12 for c in cs): sel += fs
    novo = bmesh.new(); mp = {}; uv = bm.loops.layers.uv.active; uvn = novo.loops.layers.uv.verify()
    for f in sel:
        for v in f.verts:
            if v not in mp: mp[v] = novo.verts.new(M @ v.co - CV)
    for f in sel:
        nf = novo.faces.new([mp[v] for v in f.verts]); nf.material_index = f.material_index
        if uv:
            for la, lb in zip(f.loops, nf.loops): lb[uvn].uv = la[uv].uv
    bmesh.ops.delete(bm, geom=sel, context="FACES"); bm.to_mesh(o.data); o.data.update(); bm.free()
    me = bpy.data.meshes.new("Onibus_Volante"); novo.to_mesh(me); novo.free()
    for m in o.data.materials: me.materials.append(m)
    v = bpy.data.objects.new("Onibus_Volante", me); col.objects.link(v); v.parent = raiz; v.matrix_parent_inverse = Matrix.Identity(4); v.location = CV
    print("volante:", len(sel), "faces")
# ---- assoalho da cabine e banco
dg = bpy.context.evaluated_depsgraph_get()
def raio(p, d):
    ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, R @ p, R.to_3x3() @ d)
    return (Ri @ loc, ob.name) if ok else (None, None)
piso_pedal, op = raio(Vector((CV.x, CV.y + 0.42, CV.z - 0.2)), Vector((0, 0, -1)))
print("assoalho dos pedais:", piso_pedal, op)
mat_borr = bpy.data.materials.get("rezina"); mat_met = bpy.data.materials.get("black") or mat_borr
def caixa(bm, c, t):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r["verts"]: v.co = Vector((v.co.x * t.x, v.co.y * t.y, v.co.z * t.z)) + c
def peca(nome, pivo, monta, eixo, sinal=None):
    if bpy.data.objects.get(nome): bpy.data.objects.remove(bpy.data.objects[nome], do_unlink=True)
    bm = bmesh.new(); monta(bm)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    me.materials.append(mat_borr)
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4)
    ob.location = pivo; ob.rotation_mode = "XYZ"; ob["eixo"] = eixo
    if sinal is not None: ob["sinal"] = sinal
    return ob
zp = piso_pedal.z if piso_pedal is not None else CV.z - 0.55
y_sap = CV.y + 0.40
info = {}
for nome, dx in (("Pedal_Embr", -0.17), ("Pedal_Freio", 0.0), ("Pedal_Acel", 0.15)):
    sap = Vector((CV.x + dx, y_sap, zp + 0.11))                    # centro da sapata 11 cm acima do assoalho
    pivo = sap + Vector((0, 0.10, 0.22))
    def monta(bm, sap=sap, pivo=pivo, alta=(nome == "Pedal_Acel")):
        caixa(bm, sap - pivo, Vector((0.08, 0.02, 0.13 if alta else 0.10)))                  # sapata
        meio = (sap + pivo) / 2 - pivo + Vector((0, 0.012, 0))
        haste = bmesh.ops.create_cube(bm, size=1.0)
        d = (pivo - sap); L = d.length
        for v in haste["verts"]:
            v.co = Matrix.Rotation(math.atan2(d.y, d.z), 3, "X") @ Vector((v.co.x * 0.016, v.co.y * 0.016, v.co.z * L)) + meio
    ob = peca(f"Onibus_{nome}", pivo, monta, "X", 1.0)
    info[nome] = {"sapata": [round(x, 3) for x in sap], "pivo": [round(x, 3) for x in pivo]}
# alavanca: à direita do banco, base no assoalho da cabine
# mesma posição relativa ao volante do ônibus aprovado (Busscar: alavanca 0,48 à direita, 0,35 atrás, 0,26 abaixo do aro)
base_xy = CV + Vector((0.484, -0.347, -0.263))
for o in [o for o in raiz.children_recursive if o.name == "Onibus_Alavanca"]: o.hide_set(True)
dg = bpy.context.evaluated_depsgraph_get()
pa, oa = raio(Vector((base_xy.x, base_xy.y, base_xy.z + 0.25)), Vector((0, 0, -1)))
zb = pa.z if pa is not None and pa.z > base_xy.z - 0.35 else base_xy.z
print("base da alavanca:", pa, oa)
def monta_alav(bm):
    r = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.011, radius2=0.009, depth=0.38)
    for v in r["verts"]: v.co.z += 0.19
    s = bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.028)
    for v in s["verts"]: v.co.z += 0.395
al = peca("Onibus_Alavanca", Vector((base_xy.x, base_xy.y, zb)), monta_alav, "XY")
al.data.materials.clear(); al.data.materials.append(mat_met)
info["Alavanca"] = {"pivo": [round(x, 3) for x in al.location], "assoalho": oa}
info["volante"] = [round(x, 3) for x in CV]
REL = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pecas_novos.json"
rel = json.load(open(REL)) if os.path.exists(REL) else {}
rel["Onibus"] = info; json.dump(rel, open(REL, "w"), indent=1)
print(json.dumps(info, ensure_ascii=False))
bpy.ops.wm.save_mainfile()
