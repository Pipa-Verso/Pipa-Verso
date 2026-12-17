RAIZ = "FACADE_BarbeariaDaQuebrada"
raiz = bpy.data.objects[globals().get("RAIZ", "SIGN_ReeloWear")]
dg = bpy.context.evaluated_depsgraph_get()
def tri(o):
    n = 0
    if o.type in ('MESH', 'FONT', 'CURVE') and o.name != "Collider":
        me = o.evaluated_get(dg).to_mesh(); me.calc_loop_triangles(); n = len(me.loop_triangles); o.evaluated_get(dg).to_mesh_clear()
    return n + sum(tri(c) for c in o.children)
for g in bpy.data.objects["Cavalete_Servicos"].children_recursive: print("  ", g.name, tri(g))
