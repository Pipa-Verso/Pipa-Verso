import bpy
arm = bpy.data.objects["Gato_rig"]; ad = arm.animation_data
for tr in list(ad.nla_tracks): tr.mute = True
ad.action = bpy.data.actions["deitado"]; bpy.context.scene.frame_set(0); bpy.context.view_layer.update(); P = arm.pose.bones
for n in ("escapula", "braco", "antebraco", "mao", "dedosf"):
    print(n, {l: tuple(round(x, 3) for x in P[f"{n}.{l}"].head) for l in "ED"})
print("ponta dos dedos", {l: tuple(round(x, 3) for x in P[f"dedosf.{l}"].tail) for l in "ED"})
for tr in list(ad.nla_tracks): tr.mute = False
ad.action = None
