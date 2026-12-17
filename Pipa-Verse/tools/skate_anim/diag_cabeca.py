import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['sk_ollie']
ps = []
for f in range(10, 19): sc.frame_set(f); upd(); ps.append(PH('Head').copy())
acc = [((ps[k+1]-ps[k])-(ps[k]-ps[k-1])).length*1000 for k in range(1, len(ps)-1)]
vel = [(ps[k+1]-ps[k]).length*1000 for k in range(len(ps)-1)]
print("cabeça q10–18: vel mm/q", [round(v) for v in vel], "| acc mm/q²", [round(a, 1) for a in acc])
