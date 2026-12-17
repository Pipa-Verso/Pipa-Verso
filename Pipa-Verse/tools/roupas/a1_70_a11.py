import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1, ali_11
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1, ali_11): importlib.reload(m)
bm = ali_11.moletom11(); m = camisa.objeto('A11_Moletom', bm, 'A11_Moletom', (0.95, 0.72, 0.78, 1))
print('lacos moletom', sorted(len(l) for l in camisa.lacos_borda(bm))); bm.free()
bm = ali_11.calca11(); c = camisa.objeto('A11_Calca', bm, 'A11_Calca', (0.1, 0.13, 0.25, 1))
print('virilha', round(jeans.volume_virilha(bm) * 1000, 1), 'mm'); bm.free()
V = ali_11.VAR11['rosa']
ali_1.previa(m, ali_11.regioes_moletom(V), ali_1._lin(V))
ali_1.previa(c, ali_11.regioes_calca(V), ali_1._lin('#1B2340'))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
C = ['Corpo_F', 'A11_Moletom', 'A11_Calca']
for v in ('frente', '34', 'costas', 'lado'):
    foto.ver('a11_p_' + v, C, v, perto=((0, 0, 0.70), 2.7))
foto.ver('a11_p_laco', C, 'frente', perto=((0, -0.05, 1.10), 0.25))
foto.ver('a11_p_barra', C, '34', perto=((0.05, -0.05, 0.69), 0.40))
foto.ver('a11_p_barra_virada', C, '34', perto=((0.0, 0.0, 0.14), 0.40))
bpy.ops.wm.save_mainfile()
