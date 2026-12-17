EXTRA=dict(pref='a23_v3', cols=['Corpo_F','A2_Vestido','A2_Short'], c=(0,0,0.86), d=1.7)
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
ARGS = dict(pref='a23_v1', cols=['Corpo_F', 'A2_Vestido'], c=(0, 0, 0.85), d=2.3, vistas=('frente', '34', 'lado', 'costas'))
ARGS.update(globals().get('EXTRA', {}))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ARGS['vistas']:
    foto.ver(ARGS['pref'] + '_' + vista, ARGS['cols'], vista, perto=(ARGS['c'], ARGS['d']))
EXTRA=dict(pref='a23_v3z', cols=['Corpo_F','A2_Vestido','A2_Short'], c=(0,0.03,1.06), d=0.6, vistas=('frente','34','costas','34c'))
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
ARGS = dict(pref='a23_v1', cols=['Corpo_F', 'A2_Vestido'], c=(0, 0, 0.85), d=2.3, vistas=('frente', '34', 'lado', 'costas'))
ARGS.update(globals().get('EXTRA', {}))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ARGS['vistas']:
    foto.ver(ARGS['pref'] + '_' + vista, ARGS['cols'], vista, perto=(ARGS['c'], ARGS['d']))
EXTRA=dict(pref='a23_v3b', cols=['Corpo_F','A2_Vestido','A2_Short'], c=(0.03,0,0.60), d=0.45, vistas=('frente','34'))
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
ARGS = dict(pref='a23_v1', cols=['Corpo_F', 'A2_Vestido'], c=(0, 0, 0.85), d=2.3, vistas=('frente', '34', 'lado', 'costas'))
ARGS.update(globals().get('EXTRA', {}))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ARGS['vistas']:
    foto.ver(ARGS['pref'] + '_' + vista, ARGS['cols'], vista, perto=(ARGS['c'], ARGS['d']))
