ACAO="recoil"; LADO="Left"; PESOS={0:7.0,1:7.0,2:6.0,3:4.0,4:2.0,5:1.0,6:0.3}
# Abre o braço (abdução) alguns graus em quadros escolhidos, com peso suave: corrige braço cruzando o corpo além da lei (-30°).
# Globais: ACAO, LADO, PESOS {quadro: graus}
import bpy, math
from mathutils import Quaternion, Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; ad.action = bpy.data.actions[ACAO]; W = G.matrix_world
pb = G.pose.bones[LADO + "Arm"]
for f, g in sorted(PESOS.items()):
    if abs(g) < 0.01: continue
    sc.frame_set(f); bpy.context.view_layer.update()
    sh = W @ pb.head; el = W @ G.pose.bones[LADO + "ForeArm"].head; a = (el - sh).normalized()
    fora = (W @ G.pose.bones[LADO + "Arm"].head) - (W @ G.pose.bones[("Right" if LADO == "Left" else "Left") + "Arm"].head); fora.z = 0; fora.normalize()
    ax = a.cross(fora).normalized(); Mw = W @ pb.matrix; h = Mw.translation.copy()
    pb.matrix = W.inverted() @ (Matrix.Translation(h) @ Quaternion(ax, math.radians(g)).to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw)
    bpy.context.view_layer.update(); pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
print(ACAO, LADO, "braço aberto (graus):", PESOS)
