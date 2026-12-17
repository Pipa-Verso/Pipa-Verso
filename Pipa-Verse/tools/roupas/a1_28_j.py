import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1): importlib.reload(m)
bm = ali_1.jaqueta(); j = camisa.objeto('A1_Jaqueta', bm, 'A1_Jaqueta', (0.85, 0.25, 0.45, 1))
print('lacos de borda jaqueta', sorted(len(l) for l in camisa.lacos_borda(bm))); bm.free()
ali_1.atributos_jaqueta(j); V = ali_1.VAR['rosa']
ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta())
C = ['Corpo_F', 'A1_Jaqueta', 'A1_Calca']
foto.ver('a1_p_axila', C, '34', perto=((0.16, 0.0, 0.99), 0.22))
foto.ver('a1_p_axila2', C, 'frente', perto=((0.16, 0.0, 0.99), 0.22))
foto.ver('a1_p_axila3', C, 'costas', perto=((-0.16, 0.06, 0.99), 0.22))
foto.ver('a1_p_punho3', ['A1_Jaqueta'], 'sola', perto=((0.40, 0.07, 0.93), 0.12))
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/roupas/a1_29_dbg.py", encoding='utf-8').read())
