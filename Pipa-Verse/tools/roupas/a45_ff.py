# fotos finais de conferência dos conjuntos 4 e 5 (texturas assadas, HDRI de estúdio)
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
def so(*nomes):
    for c in ('A4_Regata', 'A4_Calca', 'A4_Acessorios', 'A5_Top', 'A5_Saia', 'A5_Acessorios'):
        for o in bpy.data.collections[c].objects: o.hide_viewport = o.hide_render = o.name not in nomes
C4 = ['Corpo_F', 'A4_Regata', 'A4_Calca', 'A4_Acessorios']; C5 = ['Corpo_F', 'A5_Top', 'A5_Saia', 'A5_Acessorios']
so('A5_Top_Xadrez', 'A5_Saia_Jeans', 'A5_Polainas', 'A5_Cinto', 'A5_Lenco')
for v in ('frente', '34', 'lado', 'costas'): foto.ver('a45_F5_' + v, C5, v, perto=((0, 0.02, 0.78), 2.0))
foto.ver('a45_F5_top', C5, 'frente', perto=((0, -0.04, 1.03), 0.32))
foto.ver('a45_F5_top34', C5, '34', perto=((0.03, -0.03, 1.05), 0.30))
foto.ver('a45_F5_laco', C5, 'costas', perto=((0, 0.08, 1.20), 0.28))
foto.ver('a45_F5_saia', C5, '34', perto=((0, -0.02, 0.72), 0.55))
foto.ver('a45_F5_lenco', C5, '34', perto=((0, 0.0, 1.38), 0.40))
foto.ver('a45_F5_polaina', C5, '34', perto=((0.02, -0.02, 0.20), 0.50))
so('A4_Regata_Branca', 'A4_Calca_Azul', 'A4_Luvas_Brancas')
for v in ('frente', '34', 'costas'): foto.ver('a45_F4az_' + v, C4, v, perto=((0, 0.02, 0.72), 2.1))
so('A4_Regata_Preta', 'A4_Calca_Pink', 'A4_Luvas_Pretas')
for v in ('frente', '34', 'lado', 'costas'): foto.ver('a45_F4_' + v, C4, v, perto=((0, 0.02, 0.72), 2.1))
foto.ver('a45_F4_luva', C4, '34', perto=((0.42, -0.02, 0.94), 0.35))
