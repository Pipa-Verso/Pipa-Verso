import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
zerar()
eixo = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); larg = PH('RightHandIndex1') - PH('RightHandPinky1')
palma = (-eixo.cross(larg)).normalized()
coxa = (PH('RightUpLeg') - PH('RightHand')).normalized()
print("palma·(para a coxa)", round(palma.dot(coxa), 2), "| palma·RIGHT", round(palma.dot(RIGHT), 2), "palma·UP", round(palma.dot(UP), 2), "palma·FWD", round(palma.dot(FWD), 2))
# ponta do dedo médio: dobrar +30° em volta de dd×palma move a ponta para que lado?
pb = P['RightHandMiddle2']; dd = (PT(pb.name) - PH(pb.name)).normalized(); antes = PT('RightHandMiddle3')
girar_em(pb, dd.cross(palma), rad(30)); depois = PT('RightHandMiddle3')
print("dobrar +30 move a ponta para a palma?", round((depois - antes).normalized().dot(palma), 2))
