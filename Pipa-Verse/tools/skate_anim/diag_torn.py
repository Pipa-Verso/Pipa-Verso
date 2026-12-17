import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['xl_ollie_ar']; sc.frame_set(11); upd()
l = 'Right'; dd = torn_real(l); print("q11 torn", round(dd, 1), "medir", round(bio.medir()['Right_tornozelo'], 1))
fp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); eixo = (PH(l + 'Leg') - PH(l + 'Foot')).cross(PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
Minv = W.inverted()
for ang in (-8, 8, -20, 20):
    r = (Minv.to_3x3() @ (Quaternion(eixo, rad(ang)).to_matrix() @ fp)).to_4x4(); m = P[l + 'Foot'].matrix.copy(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
    print("gira", ang, "→ torn", round(torn_real(l), 1), "medir", round(bio.medir()['Right_tornozelo'], 1))
    r = (Minv.to_3x3() @ fp).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
