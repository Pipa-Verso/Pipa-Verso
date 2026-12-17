# Ônibus (16/10, 4ª parte): alavanca pela relação com o QUADRIL do aprovado (alavanca − quadril = 0,464 à direita, 0,09 à
# frente, 0,042 abaixo; pela relação com o volante ficava 13 cm longe e o braço ia esticado, girando 26° por quadro);
# almofada com 30 cm de fundo (a borda entrava atrás do joelho).
import bpy, bmesh
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_Onibus"]; col = raiz.users_collection[0]
PISO = 0.99; ENC_Y = 4.35; H = Vector((-0.684, 4.558, 1.569))
CV = bpy.data.objects["Onibus_Volante"].location.copy()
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
caixas("Onibus_Banco_Assento", [(Vector((-0.92, ENC_Y, PISO + 0.33)), Vector((-0.26, ENC_Y + 0.30, PISO + 0.43))),
                                 (Vector((-0.84, ENC_Y, PISO)), Vector((-0.34, ENC_Y + 0.26, PISO + 0.33)))], mat)
ALAV = H + Vector((0.464, -0.09, -0.042))
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pecas_onibus.py", encoding="utf-8").read()
for a, b in (("CV = Vector((-0.68, 5.03, 1.46))", f"CV = Vector(({CV.x}, {CV.y}, {CV.z}))"), ("y_sap = CV.y + 0.40", "y_sap = 5.01"),
             ("sap = Vector((CV.x + dx, y_sap, zp + 0.11))", "sap = Vector((CV.x + dx, y_sap, 1.10))"),
             ("base_xy = CV + Vector((0.484, -0.347, -0.263))", f"base_xy = Vector(({ALAV.x}, {ALAV.y}, {ALAV.z}))"),
             ("bpy.ops.wm.save_mainfile()", "")):
    assert a in src, a; src = src.replace(a, b)
exec(src, {"__name__": "__fila__", "bpy": bpy})
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pedestal_bus.py", encoding="utf-8").read().replace("bpy.ops.wm.save_mainfile()", ""), {"__name__": "__fila__", "bpy": bpy})
print("alavanca", tuple(round(x, 3) for x in ALAV))
bpy.ops.wm.save_mainfile()
