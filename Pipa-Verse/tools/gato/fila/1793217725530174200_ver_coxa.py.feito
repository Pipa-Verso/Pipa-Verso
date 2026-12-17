import bpy, math
arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene; PB = arm.pose.bones
for n in ("coxa.D","perna.D","braco.D","antebraco.D"):
    r=[]
    for f in range(12):
        sc.frame_set(f); bpy.context.view_layer.update(); d=(PB[n].tail-PB[n].head).normalized(); r.append(round(math.degrees(math.atan2(d.y,-d.z))))
    print(n, r)
