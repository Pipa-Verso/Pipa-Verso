import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
zerar(); vs = _malha()
print("repouso: sola mais baixa", round(min(vs[i].z for i in _PE['Left'] + _PE['Right']) * 1000, 1), "mm | CHAO", round(CHAO * 1000, 1), "mm | vértices do pé", len(_PE['Left']), len(_PE['Right']))
