import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
zerar(); vs = _malha()
for l in ('Left', 'Right'):
    sola = min(vs[i].z for i in _PE[l]); print(l, "osso da ponta acima da sola", round((PH(l + 'ToeBase').z - sola) * 100, 2), "cm | tornozelo acima da sola", round((PH(l + 'Foot').z - sola) * 100, 2), "cm")
