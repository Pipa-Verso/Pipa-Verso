ACAO="encolher_medo"; LADO="Right"; import math; PESOS={f: round(5.0*math.sin(math.pi*(f-26)/34)**2,2) for f in range(26,61)}
# Joelho para fora sem tirar o pé do lugar: gira a coxa em volta da linha quadril->tornozelo (o tornozelo fica no eixo, não se
# move) e devolve ao pé a orientação de mundo que tinha (sola continua no chão). Corrige perna encostando no corpo/outra perna.
# Globais: ACAO, LADO, PESOS {quadro: graus (positivo = joelho p/ fora)}
import bpy, math
from mathutils import Quaternion, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; ad.action = bpy.data.actions[ACAO]; W = G.matrix_world
ul = G.pose.bones[LADO + "UpLeg"]; ft = G.pose.bones[LADO + "Foot"]; lg = G.pose.bones[LADO + "Leg"]
OUTRO = "Right" if LADO == "Left" else "Left"
def rk(pb): pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=sc.frame_current)
for f, g in sorted(PESOS.items()):
    if abs(g) < 0.01: continue
    sc.frame_set(f); bpy.context.view_layer.update()
    hip = W @ ul.head; ank = W @ ft.head; knee = W @ lg.head; eixo = (ank - hip).normalized()
    fora = (W @ ul.head) - (W @ G.pose.bones[OUTRO + "UpLeg"].head); fora.z = 0; fora.normalize()
    pe_w = W @ ft.matrix
    def aplica(ang):
        Mw = W @ ul.matrix; ul.matrix = W.inverted() @ (Matrix.Translation(hip) @ Quaternion(eixo, math.radians(ang)).to_matrix().to_4x4() @ Matrix.Translation(-hip) @ Mw)
        bpy.context.view_layer.update()
    base = ul.matrix_basis.copy(); aplica(1.0); sgn = 1.0 if ((W @ lg.head) - knee).dot(fora) > 0 else -1.0
    ul.matrix_basis = base; bpy.context.view_layer.update(); aplica(sgn * g)
    ft.matrix = W.inverted() @ pe_w; bpy.context.view_layer.update()
    rk(ul); rk(ft)
print(ACAO, LADO, "joelho p/ fora (graus):", PESOS)
