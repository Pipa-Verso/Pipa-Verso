import bpy
ac = bpy.data.actions["dirigir_chevette"]
fcs = list(ac.fcurves) if hasattr(ac, "fcurves") else [fc for ly in ac.layers for st in ly.strips for cb in st.channelbags for fc in cb.fcurves]
print([ (fc.data_path.split('"')[1], fc.data_path.split(".")[-1], fc.array_index, round(fc.evaluate(1), 2)) for fc in fcs if "RightHandMiddle" in fc.data_path])
