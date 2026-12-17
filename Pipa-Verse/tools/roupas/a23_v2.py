import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, camisa, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, A)]
t0 = time.time()
bm, campo = A.montar_vestido()
o = camisa.objeto('A2_Vestido_roxo', bm, 'A2_Vestido', (0.30, 0.08, 0.55, 1)); bm.free()
print('tempo', round(time.time() - t0, 1), 'tri', sum(len(p.vertices) - 2 for p in o.data.polygons))



EXTRA=dict(pref='a23_v2', cols=['Corpo_F','A2_Vestido','A2_Short'])
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
ARGS = dict(pref='a23_v1', cols=['Corpo_F', 'A2_Vestido'], c=(0, 0, 0.85), d=2.3, vistas=('frente', '34', 'lado', 'costas'))
ARGS.update(globals().get('EXTRA', {}))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ARGS['vistas']:
    foto.ver(ARGS['pref'] + '_' + vista, ARGS['cols'], vista, perto=(ARGS['c'], ARGS['d']))
EXTRA=dict(pref='a23_v2z', cols=['Corpo_F','A2_Vestido','A2_Short'], c=(0,0.03,1.10), d=0.75, vistas=('frente','34','lado','34c'))
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
ARGS = dict(pref='a23_v1', cols=['Corpo_F', 'A2_Vestido'], c=(0, 0, 0.85), d=2.3, vistas=('frente', '34', 'lado', 'costas'))
ARGS.update(globals().get('EXTRA', {}))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ARGS['vistas']:
    foto.ver(ARGS['pref'] + '_' + vista, ARGS['cols'], vista, perto=(ARGS['c'], ARGS['d']))
