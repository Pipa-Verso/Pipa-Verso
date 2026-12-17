import bpy
for n_ in ("aiStandardSurface.007", "Lengua.007", "Ojos.007", "dientes.007"):
    m = bpy.data.materials[n_]; mx = m.node_tree.nodes["Mix"]; vc = m.node_tree.nodes["Color Attribute"]
    print(n_, mx.data_type, mx.blend_type, "fator", round(mx.inputs[0].default_value, 3), "A", tuple(round(x,3) for x in mx.inputs[6].default_value), "B", tuple(round(x,3) for x in mx.inputs[7].default_value), "attr", vc.layer_name)
for o in ("Object_308", "Object_310", "Object_312", "Object_314"):
    me = bpy.data.objects[o].data; ca = me.color_attributes
    if not ca: print(o, "sem cor"); continue
    a = ca.active_color or ca[0]; vals = [tuple(d.color) for d in a.data]
    mn = [round(min(v[i] for v in vals), 3) for i in range(3)]; mxv = [round(max(v[i] for v in vals), 3) for i in range(3)]; med = [round(sum(v[i] for v in vals) / len(vals), 3) for i in range(3)]
    print(o, a.name, a.domain, a.data_type, "min", mn, "max", mxv, "media", med)
