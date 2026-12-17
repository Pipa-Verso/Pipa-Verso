EXTRA=dict(pref='a23_v2t', cols=['A2_Vestido'], c=(0,0.03,1.15), d=0.5, vistas=('topo','34','lado'))
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
ARGS = dict(pref='a23_v1', cols=['Corpo_F', 'A2_Vestido'], c=(0, 0, 0.85), d=2.3, vistas=('frente', '34', 'lado', 'costas'))
ARGS.update(globals().get('EXTRA', {}))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ARGS['vistas']:
    foto.ver(ARGS['pref'] + '_' + vista, ARGS['cols'], vista, perto=(ARGS['c'], ARGS['d']))
