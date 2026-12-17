# Ônibus genérico (16/10): o modelo tem só o encosto do banco (sem almofada) e o volante a 47 cm do assoalho (na altura do
# banco). Refaz o posto com as relações do ônibus aprovado (medidas_antigas.json): almofada 49 cm acima do assoalho, quadril
# 26 cm à frente do encosto, volante 25,7 cm à frente e 22,1 cm acima do quadril (coluna esticada, base fica no lugar),
# pedais na distância do aprovado e alavanca na mesma relação com o volante. Referencial da raiz: frente +Y.
import bpy, bmesh
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_Onibus"]; R = raiz.matrix_world; Ri = R.inverted(); col = raiz.users_collection[0]
if raiz.get("posto_ajustado"):
    print("já ajustado")
else:
    PISO = 0.99; ENC_Y = 4.35
    H = Vector((-0.684, ENC_Y + 0.26, PISO + 0.49 + 0.095))                  # quadril
    CV0 = Vector((-0.68, 5.03, 1.46)); CV = Vector((-0.68, H.y + 0.257, H.z + 0.221)); D = CV - CV0
    vol = bpy.data.objects["Onibus_Volante"]; vol.location = vol.location + D
    # coluna de direção: ilha do Object_22.013 que vai do cubo do volante ao assoalho; topo acompanha o volante, base fica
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
        if all(-0.76 < c.x < -0.60 and 4.96 < c.y < 5.41 and 0.55 < c.z < 1.48 for c in cs) and len(s) > 30:
            for a in s:
                c = M @ a.co; t = max(0.0, min(1.0, (c.z - 0.561) / (1.471 - 0.561)))
                a.co = Mi @ (c + D * t)
            n += len(s)
    bm.to_mesh(o.data); o.data.update(); bm.free()
    print("coluna esticada, vértices:", n)
    # material do encosto (raio no encosto)
    dg = bpy.context.evaluated_depsgraph_get()
    ok, loc, nor, fi, ob, _ = bpy.context.scene.ray_cast(dg, R @ Vector((-0.6, 4.7, 1.6)), R.to_3x3() @ Vector((0, -1, 0)))
    mat = ob.data.materials[ob.data.polygons[fi].material_index] if ok and ob.data.materials else None
    print("encosto:", ok and ob.name, mat and mat.name)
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
    caixas("Onibus_Banco_Assento", [(Vector((-0.92, ENC_Y, PISO + 0.39)), Vector((-0.26, ENC_Y + 0.46, PISO + 0.49))),
                                     (Vector((-0.84, ENC_Y, PISO)), Vector((-0.34, ENC_Y + 0.36, PISO + 0.39)))], mat)
    caixas("Onibus_Suporte_Pedais", [(Vector((-0.92, H.y + 0.58, H.z - 0.17)), Vector((-0.44, 5.42, H.z - 0.13)))],
           bpy.data.materials.get("black"))
    raiz["posto_ajustado"] = True
    # pedais e alavanca: mesmo gerador, com o volante novo e as sapatas na distância do aprovado (bola 46 cm à frente e
    # 35 cm abaixo do quadril)
    src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pecas_onibus.py", encoding="utf-8").read()
    src = src.replace("CV = Vector((-0.68, 5.03, 1.46))", f"CV = Vector(({CV.x}, {CV.y}, {CV.z}))")
    src = src.replace("y_sap = CV.y + 0.40", f"y_sap = {H.y + 0.48}")
    src = src.replace("sap = Vector((CV.x + dx, y_sap, zp + 0.11))", f"sap = Vector((CV.x + dx, y_sap, {H.z - 0.365}))")
    src = src.replace("bpy.ops.wm.save_mainfile()", "")
    exec(src, {"__name__": "__fila__", "bpy": bpy})
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\pedestal_bus.py", encoding="utf-8").read().replace("bpy.ops.wm.save_mainfile()", ""), {"__name__": "__fila__", "bpy": bpy})
    print("quadril", tuple(round(x, 3) for x in H), "volante", tuple(round(x, 3) for x in CV))
bpy.ops.wm.save_mainfile()
