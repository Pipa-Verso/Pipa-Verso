import bpy, math
from mathutils import Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['sk_deslizar']; sc.frame_set(0); upd()
def ax(v): return f"(fwd {v.dot(FWD):+.2f} right {v.dot(RIGHT):+.2f} up {v.z:+.2f})"
for l in ('Left', 'Right'):
    t = (PH(l+'Leg') - PH(l+'UpLeg')).normalized(); s = (PH(l+'Foot') - PH(l+'Leg')).normalized(); f = (PH(l+'ToeBase') - PH(l+'Foot')).normalized()
    n = t.cross(s).normalized(); dobra = (s - t * t.dot(s)).normalized()
    print(l, "coxa", ax(t), "| canela", ax(s), "| dobra do joelho", ax(dobra), "| pé", ax(f), "| normal plano", ax(n), "| asin(f·n)", round(math.degrees(math.asin(max(-1, min(1, f.dot(n))))), 1))
    print("   quadril art", ax(PH(l+'UpLeg') - ORIG), "tornozelo", ax(PH(l+'Foot') - ORIG))
m = bio.medir(); print({k: round(v, 1) for k, v in m.items() if 'joelho' in k or 'quadril' in k})
