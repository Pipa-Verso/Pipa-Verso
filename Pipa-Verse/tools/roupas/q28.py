import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
o = bpy.data.objects['Calca_C5']; sc = bpy.context.scene
c = bpy.data.collections['CLC_5']
if c.name not in sc.collection.children: sc.collection.children.link(c)
lc = bpy.context.view_layer.layer_collection.children.get('CLC_5'); lc.hide_viewport = False
t0 = time.time(); tx.fazer('Calca_C5', tx.JN[5]); print('JNX C5', round(time.time() - t0, 1))
foto.hdri(); sc = bpy.context.scene
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
c = bpy.data.collections['CLC_5']
if c.name not in sc.collection.children: sc.collection.children.link(c)
G = ['Corpo_F', 'CLC_5']
foto.ver('q23_C5_frente', G, 'frente', perto=((0, 0, 0.47), 1.30))
foto.ver('q23_C5_costas', G, 'costas', perto=((0, 0, 0.47), 1.30))
foto.ver('q23_C5_perto', G, '34', perto=((0.04, -0.02, 0.62), 0.55))
foto.ver('q28_C5_rasgo', G, 'frente', perto=((0.064, -0.05, 0.53), 0.22))
sc.collection.children.unlink(c)
for cc in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(cc.name)
    if lc: lc.hide_viewport = cc.name not in ('Vitrine_Calcas', 'Foto')
bpy.ops.wm.save_mainfile()
