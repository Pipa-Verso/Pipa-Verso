# Ônibus (16/10, 3ª parte) pelas medições do motorista: coxas entravam 5 cm na almofada -> almofada 6 cm mais baixa (topo a
# 43 cm do assoalho; o quadril fica onde está); a barriga encostava no aro de baixo do volante (raio 26 cm) -> volante 8 cm
# para a frente (coluna esticada de novo); tornozelo passava de 35° no freio -> sapatas 8 cm mais perto.
import bpy, bmesh
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_Onibus"]; R = raiz.matrix_world; Ri = R.inverted(); col = raiz.users_collection[0]
PISO = 0.99; ENC_Y = 4.35; H = Vector((-0.684, 4.61, 1.575))
D = Vector((0, 0.08, 0))
vol = bpy.data.objects["Onibus_Volante"]; vol.location = vol.location + D; CV = vol.location.copy()
o = bpy.data.objects["Object_22.013"]; M = Ri @ o.matrix_world; Mi = M.inverted()
bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set(); n = 0
for v in bm.verts:
    if v.index in vis: continue
    s, p = [], [v]; vis.add(v.index)
    while p:
        a = p.pop(); s.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vis: vis.add(b.index); p.append(b)
    cs = [M @ a.co for a in s]
    if len(s) > 30 and all(-0.76 < c.x < -0.60 and 4.75 < c.y < 5.42 and 0.55 < c.z < 1.86 for c in cs):
        top = max(c.z for c in cs)
        for a in s:
            c = M @ a.co; t = max(0.0, min(1.0, (c.z - 0.561) / (top - 0.561))); a.co = Mi @ (c + D * t)
        n += len(s)
bm.to_mesh(o.data); o.data.update(); bm.free(); print("coluna:", n)
mat = bpy.data.objects["Onibus_Banco_Assento"].data.materials[0]
def caixas(nome, lista, material):
    if bpy.data.objects.get(nome): bpy.data.objects.remove(bpy.data.objects[nome], do_unlink=True)
    bm = bmesh.new()
    for lo, hi in lista:
        r = bmesh.ops.create_cube(bm, size=1.0); c = (lo + hi) / 2; t = hi - lo
        for v in r["verts"]: v.co = Vector((v.co.x * t.x, v.co.y * t.y, v.co.z * t.z)) + c
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    if material: me.materials.append(material)
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4)
    return ob
caixas("Onibus_Banco_Assento", [(Vector((-0.92, ENC_Y, PISO + 0.33)), Vector((-0.26, ENC_Y + 0.46, PISO + 0.43))),
                                 (Vector((-0.84, ENC_Y, PISO)), Vector((-0.34, ENC_Y + 0.36, PISO + 0.33)))], mat)
y_sap = H.y + 0.40; z_sap = PISO + 0.11; z_piv = z_sap + 0.22; y_piv = y_sap + 0.10
caixas("Onibus_Suporte_Pedais", [(Vector((-0.92, y_piv - 0.02, z_piv - 0.02)), Vector((-0.44, 5.42, z_piv + 0.02)))], bpy.data.materials.get("black"))
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pecas_onibus.py", encoding="utf-8").read()
src = src.replace("CV = Vector((-0.68, 5.03, 1.46))", f"CV = Vector(({CV.x}, {CV.y}, {CV.z}))")
src = src.replace("y_sap = CV.y + 0.40", f"y_sap = {y_sap}")
src = src.replace("sap = Vector((CV.x + dx, y_sap, zp + 0.11))", f"sap = Vector((CV.x + dx, y_sap, {z_sap}))")
src = src.replace("bpy.ops.wm.save_mainfile()", "")
exec(src, {"__name__": "__fila__", "bpy": bpy})
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pedestal_bus.py", encoding="utf-8").read().replace("bpy.ops.wm.save_mainfile()", ""), {"__name__": "__fila__", "bpy": bpy})
print("volante", tuple(round(x, 3) for x in CV))
bpy.ops.wm.save_mainfile()
