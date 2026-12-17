import bpy
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["sentar"]
ii = [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == "dedosf.E" and x.weight > 0.5 and v.co.z < 0.012]
ant = None; antb = None
for f in range(0, 37, 2):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    c = sum((me.vertices[i].co for i in ii), me.vertices[ii[0]].co * 0) / len(ii); g.evaluated_get(dg).to_mesh_clear()
    P = arm.pose.bones; b = P["dedosf.E"].head.copy(); pu = P["mao.E"].head.copy(); om = P["escapula.E"].tail.copy()
    print(f"q{f:2d} sola {tuple(round(x,4) for x in c)} osso {tuple(round(x,4) for x in b)} punho {tuple(round(x,3) for x in pu)} ombro→punho {(pu-om).length:.4f}" + (f" Δsola {(c-ant).length*1000:.1f} Δosso {(b-antb).length*1000:.1f}" if ant else ""))
    ant, antb = c, b
