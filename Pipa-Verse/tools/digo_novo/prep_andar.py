import bpy
def incluir(l):
    for c in l.children:
        if c.name == "Digo_novo_original": c.exclude = False
        incluir(c)
incluir(bpy.context.view_layer.layer_collection)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
print("fps", bpy.context.scene.render.fps, "mods", [(m.type, getattr(m, "object", None) and m.object.name) for m in M.modifiers], "pai", M.parent and M.parent.name)
print("ossos", [b.name for b in R.data.bones])
for b in ("Hips","LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase","LeftShoulder","LeftArm","LeftForeArm","LeftHand","Spine2","Neck","Head"):
    bb = R.data.bones[b]; print(b, tuple(round(v,3) for v in bb.head_local), tuple(round(v,3) for v in bb.tail_local))
