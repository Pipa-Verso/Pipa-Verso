import bpy
for o in bpy.data.objects:
    print(o.name, o.type, "oculto" if o.hide_get() else "", tuple(round(v,3) for v in o.matrix_world.translation), tuple(round(v,3) for v in o.dimensions))
print("acoes", [a.name for a in bpy.data.actions])
G = bpy.data.objects["Genies"]
print("ossos", len(G.pose.bones), [b.name for b in G.pose.bones][:80])
