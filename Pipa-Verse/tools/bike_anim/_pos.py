import bpy
G=bpy.data.objects["Genies"]; BR=bpy.data.objects["BMX_Azul"]
print("Genies", tuple(round(v,4) for v in G.matrix_world.translation), "rot", tuple(round(v,3) for v in G.matrix_world.to_euler()))
print("BMX", tuple(round(v,4) for v in BR.matrix_world.translation), "parent", BR.parent, "act", BR.animation_data.action.name if BR.animation_data and BR.animation_data.action else None)
a=bpy.data.actions["bmx_bunnyhop_bike_APROVADA"]
for fc in a.fcurves: print(fc.data_path, fc.array_index, [round(k.co[1],4) for k in fc.keyframe_points][:3])
