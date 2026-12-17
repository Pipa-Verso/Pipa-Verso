import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
r = bpy.data.objects['Digo_novo_rig']
for n in ('RightArm', 'RightForeArm', 'RightHand'):
    pb = r.pose.bones[n]; print(n, [round(x,3) for x in (r.matrix_world @ pb.head)], [round(x,3) for x in (r.matrix_world @ pb.tail)])
foto.ver('mo_frente', ['Molde'], 'frente', perto=((0, 0, 0.77), 2.2))
