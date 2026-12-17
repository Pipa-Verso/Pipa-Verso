import bpy
from mathutils import Vector
G = bpy.data.objects['Genies']; P = G.pose.bones; W = G.matrix_world; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['empurrar_bmx']; sc.frame_set(0); bpy.context.view_layer.update()
gl = bpy.data.objects['Grip']; gr = bpy.data.objects['Grip.001']
def ctr(o): bb = [o.matrix_world @ Vector(v) for v in o.bound_box]; return sum(bb, Vector()) / 8, bb
cl, bl = ctr(gl); cr, br = ctr(gr)
eixo = (cr - cl).normalized()
for nome, c, bb in (('Grip', cl, bl), ('Grip.001', cr, br)):
    ts = [(p - c).dot(eixo) for p in bb]; lado = 'Left' if (W @ P['LeftHand'].head - c).length < (W @ P['RightHand'].head - c).length else 'Right'
    print(nome, "mão", lado, "manopla de", round(min(ts) * 100, 1), "a", round(max(ts) * 100, 1), "cm (+ = para o lado da outra manopla)")
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        t = ((W @ P[f'{lado}Hand{d}1'].head) - c).dot(eixo); tp = ((W @ P[f'{lado}Hand{d}3'].tail) - c).dot(eixo)
        print("   ", d, "base", round(t * 100, 1), "ponta", round(tp * 100, 1))
