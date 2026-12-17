import bpy, math
def tri(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
corpo = [o for o in bpy.data.collections["Kia"].all_objects if o.type == 'MESH' and "_Roda_" not in o.name and len(o.data.polygons) > 0]
antes = sum(tri(o) for o in corpo)
for o in corpo:
    if tri(o) < 1500: continue
    md = o.modifiers.new("plan", 'DECIMATE'); md.decimate_type = 'DISSOLVE'; md.angle_limit = math.radians(1.5)
    md.delimit = {'UV', 'SEAM', 'SHARP', 'MATERIAL'}
    with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=md.name)
    t = sum(1 for p in o.data.polygons)
    tm = o.modifiers.new("tri", 'TRIANGULATE')
    with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=tm.name)
print("Kia carroceria:", antes, "->", sum(tri(o) for o in corpo), "triângulos")
bpy.app.driver_namespace["suf_foto"] = "planar"
bpy.ops.wm.save_mainfile()
