import bpy, math
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions["sentar"]
ii = [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == "dedost.E" and x.weight > 0.5 and v.co.z < 0.012]
ant = None
for f in range(0, 33):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    c = sum((me.vertices[i].co for i in ii), me.vertices[ii[0]].co * 0) / len(ii); g.evaluated_get(dg).to_mesh_clear()
    P = arm.pose.bones; r6 = P["rabo6"]; d6 = (r6.tail - r6.head).normalized()
    print(f"q{f:2d} sola TE centro {tuple(round(x,4) for x in c)}" + (f" Δ {(c - ant).length*1000:.2f}mm" if ant else "") + f" | dedost.E cabeça {tuple(round(x,3) for x in P['dedost.E'].head)} | rabo6 cab {tuple(round(x,3) for x in r6.head)} dir {tuple(round(x,2) for x in d6)}")
    ant = c
