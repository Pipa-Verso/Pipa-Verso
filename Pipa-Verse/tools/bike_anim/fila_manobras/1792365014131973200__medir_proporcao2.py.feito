import bpy
from mathutils import Vector, Matrix
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; BR = bpy.data.objects["BMX_Azul"]
bpy.app.driver_namespace["_man"] = []
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
O = G.matrix_world.translation.copy(); O.z = 0
if BR.animation_data: BR.animation_data.action = None
BR.location = (O.x, O.y, 0); BR.rotation_euler = (0, 0, 0)
for o in BR.children:
    if o.animation_data: o.animation_data.action = None
bpy.context.view_layer.update()
for o in BR.children:
    if "repouso" in o: o.matrix_world = BR.matrix_world @ Matrix([o["repouso"][k * 4:k * 4 + 4] for k in range(4)])
bpy.context.view_layer.update()
W = G.matrix_world
def P(b): return W @ G.pose.bones[b].head
dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); vs = [CORPO.matrix_world @ v.co for v in me.vertices]; CORPO.evaluated_get(dg).to_mesh_clear()
zmin = min(v.z for v in vs)
hx = P("Hips").x
virilha = min(v.z for v in vs if abs(v.x - hx) < 0.012 and v.z > zmin + 0.35 and v.z < P("Hips").z + 0.05)
print(f"virilha (entrepernas) {virilha - zmin:.3f} m | altura {max(v.z for v in vs) - zmin:.3f}")
PE = {o.name: o for o in BR.children}
def bb(n): o = PE[n]; return [o.matrix_world @ Vector(v) for v in o.bound_box]
def cen(n): c = bb(n); return sum(c, Vector()) / 8
g0 = min(v.z for v in bb("Back Wheel"))
fw, bw = cen("Front Wheel"), cen("Back Wheel"); bbc = cen("Dental wheel")
print(f"roda {max(v.z for v in bb('Back Wheel')) - g0:.3f} | entre-eixos {abs(fw.y - bw.y):.3f} | movimento central {bbc.z - g0:.3f}")
print(f"selim topo {max(v.z for v in bb('Seat')) - g0:.3f} | selim centro atrás do pedivela {cen('Seat').y - bbc.y:+.3f}")
print(f"manoplas centro {cen('Grip').z - g0:.3f} / {cen('Grip.001').z - g0:.3f} | à frente do pedivela {bbc.y - cen('Grip').y:.3f}")
print(f"stem {cen('Stem').z - g0:.3f} | topo do quadro (Frameset) {max(v.z for v in bb('Frameset')) - g0:.3f}")
ht = cen("Silver iron"); st = cen("Iron Bar")
print(f"tubo superior efetivo (caixa→canote, horizontal) {abs(ht.y - st.y):.3f} | largura do guidão {(cen('Grip') - cen('Grip.001')).length:.3f}")
cr = [v for v in bb("Crankset.001")]
print(f"pedivela (comprimento aprox.) {max((v - bbc).length for v in cr):.3f}")
