ACAO="susto"; OSSOS=["RightArm","RightForeArm","RightHand","RightForeArmTwist1Bind","RightForeArmTwist2Bind","RightForeArmTwist3Bind","RightUpLeg","RightLeg","RightFoot","RightToeBase"]; Q0=45; Q1=69; PASSES=1
# Suaviza as curvas de alguns ossos num trecho (média 1-2-1, PASSES vezes). Globais: ACAO, OSSOS, Q0, Q1, PASSES
import bpy
a = bpy.data.actions[ACAO]
fcs = [fc for fc in (a.fcurves if hasattr(a, "fcurves") and len(a.fcurves) else [c for l in a.layers for s in l.strips for cb in s.channelbags for c in cb.fcurves])
       if any(f'pose.bones["{o}"]' in fc.data_path for o in OSSOS)]
n = 0
for fc in fcs:
    kp = {int(round(k.co.x)): k for k in fc.keyframe_points}
    for _ in range(PASSES):
        v = {f: kp[f].co.y for f in kp}
        for f in range(Q0, Q1 + 1):
            if f - 1 in v and f + 1 in v and f in kp: kp[f].co.y = 0.25 * v[f - 1] + 0.5 * v[f] + 0.25 * v[f + 1]
    for k in fc.keyframe_points: k.interpolation = 'LINEAR' if False else k.interpolation
    fc.update(); n += 1
print("curvas suavizadas:", n)
