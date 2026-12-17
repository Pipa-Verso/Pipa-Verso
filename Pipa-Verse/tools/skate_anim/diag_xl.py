import bpy, json
from mathutils import Matrix, Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
d = json.load(open(r"C:\re_skate\amostras\R_Com_Pushing_Light.json")); C = Matrix(((-1,0,0),(0,0,-1),(0,1,0)))
pu = lambda v: C @ Vector(v[:3])
arm.animation_data.action = bpy.data.actions['xl_remar']
for f in (0, 10, 14, 20, 30):
    sc.frame_set(f); upd(); fr = d['q'][f]; off = PH('Hips') - pu(fr['Hips'])
    def er(n): return round(((pu(fr[n]) + off) - PH(n)).length * 100, 1)
    print(f"q{f}: erro cm mãoE {er('LeftHand')} mãoD {er('RightHand')} pé E {er('LeftFoot')} pé D {er('RightFoot')} | sola D acima do chão {round((PH('RightFoot').z - ANK0['Right'] - CHAO)*100,1)} cm | jogo: pé D acima do Bone {round((fr['RightFoot'][1]-fr['Bone'][1])*100,1)} cm, pé E {round((fr['LeftFoot'][1]-fr['Bone'][1])*100,1)}")
print("ANK0", {k: round(v*100,1) for k,v in ANK0.items()})
