import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
TRAVEL = -RIGHT
for acao in ("sk_remar", "sk_deslizar"):
    arm.animation_data.action = bpy.data.actions[acao]; sc.frame_set(5); upd()
    fp, rp, upp = (lambda D: ((D @ FWD).normalized(), (D @ RIGHT).normalized(), (D @ UP).normalized()))((W @ P['Hips'].matrix).to_3x3().normalized() @ bio.R0['Hips'].inverted())
    fc = ((W @ P['Spine2'].matrix).to_3x3().normalized() @ bio.R0['Spine2'].inverted() @ FWD).normalized()
    pe = lambda l: (PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
    print(f"{acao} q5: pelve·travel={fp.dot(TRAVEL):+.2f} pelve·FWD={fp.dot(FWD):+.2f} | peito·travel={fc.dot(TRAVEL):+.2f} | pé esq·travel={pe('Left').dot(TRAVEL):+.2f} pé dir·travel={pe('Right').dot(TRAVEL):+.2f}")
