import bpy
raiz = bpy.data.objects[globals().get("RAIZ", "SIGN_ReeloWear")]
dg = bpy.context.evaluated_depsgraph_get()
def tri(o):
    n = 0
    if o.type in ('MESH', 'FONT', 'CURVE') and o.name != "Collider":
        me = o.evaluated_get(dg).to_mesh(); me.calc_loop_triangles(); n = len(me.loop_triangles); o.evaluated_get(dg).to_mesh_clear()
    return n + sum(tri(c) for c in o.children)
for g in raiz.children: print(f"{g.name:22s} {tri(g):6d}")
for g in [c for c in bpy.data.objects["Text_Main.001"].children] if bpy.data.objects.get("Text_Main.001") else []: print("  ", g.name, tri(g))
tm = next(c for c in raiz.children if c.name.startswith("Text_Main"))
for w in tm.children:
    let = sum(tri(c) for c in w.children if not c.name.endswith("contorno")); con = sum(tri(c) for c in w.children if c.name.endswith("contorno"))
    print("   ", w.name, "letras", let, "contorno", con)
