import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; BR = bpy.data.objects["BMX_Azul"]
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
W = G.matrix_world
def P(b): return W @ G.pose.bones[b].head
def T(b): return W @ G.pose.bones[b].tail
dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); vs = [CORPO.matrix_world @ v.co for v in me.vertices]; CORPO.evaluated_get(dg).to_mesh_clear()
zmin = min(v.z for v in vs); zmax = max(v.z for v in vs)
print(f"AVATAR altura (malha) {zmax - zmin:.3f} m")
coxa = (P("LeftLeg") - P("LeftUpLeg")).length; canela = (P("LeftFoot") - P("LeftLeg")).length
print(f"  quadril (articulação) acima do chão {P('LeftUpLeg').z - zmin:.3f} | coxa {coxa:.3f} canela {canela:.3f} | tornozelo acima do chão {P('LeftFoot').z - zmin:.3f}")
# entrepernas: menor z da malha na região entre as pernas perto do eixo
virilha = min(v.z for v in vs if abs(v.x - P('Hips').x) < 0.03 and abs(v.y - P('Hips').y) < 0.08 and v.z > zmin + 0.3)
print(f"  entrepernas (virilha) acima do chão {virilha - zmin:.3f}")
braco = (P("LeftForeArm") - P("LeftArm")).length; ante = (P("LeftHand") - P("LeftForeArm")).length; mao = (T("LeftHandMiddle3") - P("LeftHand")).length
print(f"  ombro acima do chão {P('LeftArm').z - zmin:.3f} | braço {braco:.3f} antebraço {ante:.3f} mão {mao:.3f} | total {braco+ante+mao:.3f}")
print(f"  largura de ombros {(P('LeftArm') - P('RightArm')).length:.3f} | largura de quadril {(P('LeftUpLeg') - P('RightUpLeg')).length:.3f}")
# BMX (repouso, BR na origem do corpo)
PE = {o.name: o for o in BR.children}
def bb(n):
    o = PE[n]; c = [o.matrix_world @ Vector(v) for v in o.bound_box]; return c
def cen(n): c = bb(n); return sum(c, Vector()) / 8
def top(n): return max(v.z for v in bb(n))
fw, bw = cen("Front Wheel"), cen("Back Wheel")
g0 = min(v.z for v in bb("Back Wheel"))
print(f"BMX roda {top('Back Wheel') - g0:.3f} m (aro 20 = 0,508) | entre-eixos {(fw - bw).length:.3f}")
print(f"  selim topo {top('Seat') - g0:.3f} | manoplas altura {cen('Grip').z - g0:.3f} | stem {cen('Stem').z - g0:.3f} | pedivela (centro) {cen('Dental wheel').z - g0:.3f}")
bbx = cen("Dental wheel")
print(f"  alcance: manopla à frente do pedivela {abs(cen('Grip').y - bbx.y):.3f} | selim atrás do pedivela {abs(cen('Seat').y - bbx.y):.3f}")
print(f"  tubo superior (caixa→selim, horizontal) {abs(cen('Stem').y - cen('Seat').y):.3f} | largura do guidão {(cen('Grip') - cen('Grip.001')).length:.3f}")
