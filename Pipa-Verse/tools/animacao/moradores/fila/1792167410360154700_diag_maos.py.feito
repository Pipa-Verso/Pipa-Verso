import bpy
G=bpy.data.objects["Genies"]; W=G.matrix_world; sc=bpy.context.scene
pos={}
for f in range(4,72):
    sc.frame_set(f); bpy.context.view_layer.update()
    pos[f]={b:(W@G.pose.bones[b].head).copy() for b in ("LeftHand","RightForeArm","Neck","Head","Spine2")}
for b in ("LeftHand","RightForeArm","Neck"):
    print(b)
    for f in list(range(7,16))+list(range(59,69)):
        a=(pos[f+1][b]-pos[f][b])-(pos[f][b]-pos[f-1][b]); v=pos[f+1][b]-pos[f][b]
        print(f"  q{f} vel({v.x*1000:+5.1f},{v.y*1000:+5.1f},{v.z*1000:+5.1f}) acc({a.x*1000:+5.1f},{a.y*1000:+5.1f},{a.z*1000:+5.1f})")
