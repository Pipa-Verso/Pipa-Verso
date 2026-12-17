exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
import math
MS=[o for o in SK.children_recursive if o.type=='MESH']
LOC={o.name:[v.co.copy() for v in o.data.vertices] for o in MS}
def dmin():
    return min((o.matrix_world@v).z for o in MS for v in LOC[o.name])
a=bpy.data.actions['xl_ollie_APROVADA']; G.animation_data.action=a; SK.animation_data.action=bpy.data.actions['xl_ollie_APROVADA_skate']
for f in range(21):
    sc.frame_set(f); upd()
    n=normal_shape(); T=SK.matrix_world@M0.inverted(); Fb=(T.to_3x3().normalized()@Vector((0,-1,0)))
    print(f,"deck_min_real",round(dmin()-CHAO,3),"incl_nose",round(math.degrees(math.asin(Fb.z)),1),"hips",round(PH('Hips').z,3), "skz", round(SK.matrix_world.translation.z,3))
