import bpy
print([ (o.name, o.type, o.parent.name if o.parent else None, bool(o.animation_data and o.animation_data.action)) for o in bpy.data.objects if any(k in o.name.lower() for k in ("cel", "phone", "lata", "fone"))])
print("acoes cel:", [a.name for a in bpy.data.actions if "cel" in a.name.lower()])
G = bpy.data.objects["Genies"]
print("F (pé E):", (G.pose.bones["LeftToeBase"].head - G.pose.bones["LeftFoot"].head).normalized())
