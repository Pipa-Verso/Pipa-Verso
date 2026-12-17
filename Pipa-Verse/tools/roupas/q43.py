import bpy, sys, importlib, traceback; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
esq = bpy.data.objects['Esq_F']
REFS = [('WardrobeGear/recUs2xpMS5y5s3u2', 'Ref_vibe_F'), ('WardrobeGear/recUwZQ0XC2WjLGmQ', 'Ref_fresh_F'), ('WardrobeGear/307654511fdd70db', 'Ref_chunky_F'),
        ('WardrobeGear/reclI93yVNY1Giqf3', 'Ref_slide_F')]
for pid, nome in REFS:
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    try:
        for ob in ip.importar(pid, nome, False):
            ob.parent = esq; md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = esq
            for p in ob.data.polygons: p.use_smooth = True
    except Exception:
        print('FALHOU', nome); traceback.print_exc()
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for nome in ('Ref_tenis_F', 'Ref_canvas_F', 'Ref_vibe_F', 'Ref_fresh_F', 'Ref_chunky_F'):
    c = bpy.data.collections.get(nome)
    if not c or not c.objects: continue
    for o in c.objects:
        for p in o.data.polygons: p.use_smooth = True
    foto.ver(f'q43_{nome}', ['Corpo_F', nome], '34', perto=((0.07, -0.05, 0.04), 0.34))
