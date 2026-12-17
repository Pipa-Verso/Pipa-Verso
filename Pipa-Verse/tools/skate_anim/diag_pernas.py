import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
arm.animation_data.action = bpy.data.actions['xl_remar']
for f in (0, 30):
    sc.frame_set(f); upd(); vs = _malha()
    for mb in ('perna_Left', 'perna_Right'):
        r = medir_membro(mb, vs)
        for alvo, (pen, nrm, cont, fundo) in r.items():
            if pen > 0.002:
                perto = min(('LeftUpLeg','LeftLeg','LeftFoot','RightUpLeg','RightLeg','RightFoot','Hips','Spine'), key=lambda b: (PH(b) - fundo).length)
                print(f"q{f} {mb}×{alvo}: {round(pen*1000)} mm, {cont} vért., perto de {perto}, altura {round((fundo.z-CHAO)*100)} cm")
    print(f"q{f} joelhos: distância {round((PH('LeftLeg')-PH('RightLeg')).length*100,1)} cm | tornozelos {round((PH('LeftFoot')-PH('RightFoot')).length*100,1)} cm")
