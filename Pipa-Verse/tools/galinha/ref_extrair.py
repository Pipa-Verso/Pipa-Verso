# Extrai da galinha de referência, por ação e quadro: posições (mundo) dos pivôs e matrizes dos ossos do corpo/pescoço/cabeça.
import bpy, json
bpy.data.collections["Galinha_rig_ref"].hide_viewport = False
arm = bpy.data.objects["Object_5.001"]; rig = bpy.data.objects["chicken-rig"]; sc = bpy.context.scene
OSSOS = [b.name for b in arm.pose.bones]
saida = {}
for ac in bpy.data.actions:
    if not ac.name.startswith("chicken-rig|"): continue
    for ob in (arm, rig): ob.animation_data.use_nla = False; ob.animation_data.action = ac; ob.animation_data.action_slot = [s for s in ac.slots if s.name_display == ob.name][0]
    f0, f1 = map(int, ac.frame_range); q = []
    for f in range(f0, f1 + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); M = arm.matrix_world
        d = {}
        for n in OSSOS:
            pb = arm.pose.bones[n]; W = M @ pb.matrix
            d[n] = {"h": list(M @ pb.head), "t": list(M @ pb.tail), "m": [list(r) for r in W]}
        q.append(d)
    saida[ac.name.split("|")[1]] = q
json.dump(saida, open(r"D:\Pipa Verse\Pipa-Verse\tools\galinha\ref_poses.json", "w"))
bpy.data.collections["Galinha_rig_ref"].hide_viewport = True
print({k: len(v) for k, v in saida.items()})
