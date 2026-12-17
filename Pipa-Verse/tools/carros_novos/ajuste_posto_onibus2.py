# Ônibus (16/10, 2ª parte): embaixo do painel o assoalho desce para 0,63 (vão) e os calcanhares caíam nele -> chapa de apoio
# dos pés no nível da cabine (0,99); sapatas 11 cm acima do assoalho (relação do Chevette aprovado: com 22 cm o tornozelo
# passaria de 20°); barra de suporte na altura do giro dos pedais.
import bpy, bmesh
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_Onibus"]; col = raiz.users_collection[0]
PISO = 0.99; H = Vector((-0.684, 4.61, 1.575)); CV = Vector((-0.68, 4.867, 1.796))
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
y_sap = H.y + 0.48; z_sap = PISO + 0.11; z_piv = z_sap + 0.22; y_piv = y_sap + 0.10
caixas("Onibus_Apoio_Pes", [(Vector((-1.00, 4.78, PISO - 0.36)), Vector((-0.38, 5.44, PISO)))], bpy.data.materials.get("rezina"))
caixas("Onibus_Suporte_Pedais", [(Vector((-0.92, y_piv - 0.02, z_piv - 0.02)), Vector((-0.44, 5.42, z_piv + 0.02)))], bpy.data.materials.get("black"))
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pecas_onibus.py", encoding="utf-8").read()
src = src.replace("CV = Vector((-0.68, 5.03, 1.46))", f"CV = Vector(({CV.x}, {CV.y}, {CV.z}))")
src = src.replace("y_sap = CV.y + 0.40", f"y_sap = {y_sap}")
src = src.replace("sap = Vector((CV.x + dx, y_sap, zp + 0.11))", f"sap = Vector((CV.x + dx, y_sap, {z_sap}))")
src = src.replace("bpy.ops.wm.save_mainfile()", "")
exec(src, {"__name__": "__fila__", "bpy": bpy})
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pedestal_bus.py", encoding="utf-8").read().replace("bpy.ops.wm.save_mainfile()", ""), {"__name__": "__fila__", "bpy": bpy})
bpy.ops.wm.save_mainfile()
