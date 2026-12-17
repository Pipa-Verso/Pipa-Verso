import bpy
sc=bpy.context.scene
print("cena",sc.name,"quadro",sc.frame_current, "fps",sc.render.fps)
for o in bpy.data.objects:
    print(o.type, repr(o.name), "pai", o.parent.name if o.parent else None, "esc", tuple(round(x,3) for x in o.scale), "acao", (o.animation_data.action.name if o.animation_data and o.animation_data.action else None), "vis", o.visible_get())
for a in bpy.data.actions: print("ACAO", a.name, tuple(a.frame_range), a.users)
for c in o.constraints if False else []: pass
