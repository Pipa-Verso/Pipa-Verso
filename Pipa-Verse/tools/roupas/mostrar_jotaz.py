# vitrine: as 6 camisas Jotaz lado a lado, cada uma num corpo (instâncias de coleção; as peças continuam na origem)
import bpy
sc = bpy.context.scene
vit = bpy.data.collections.get('Vitrine_Jotaz') or bpy.data.collections.new('Vitrine_Jotaz')
if vit.name not in sc.collection.children: sc.collection.children.link(vit)
for o in list(vit.objects): bpy.data.objects.remove(o)
corpo = bpy.data.collections['Corpo_F']
for i, n in enumerate((1, 5, 6, 7, 8, 9)):
    cn = f'JZ_{n}'; c = bpy.data.collections.get(cn) or bpy.data.collections.new(cn)
    o = bpy.data.objects[f'Camiseta_J{n}']
    for u in list(o.users_collection):
        if u.name != cn: u.objects.unlink(o)
    if o.name not in c.objects: c.objects.link(o)
    o.hide_viewport = o.hide_render = False
    x = i * 1.3
    for alvo, nome in ((corpo, f'vit_corpo_{n}'), (c, f'vit_camisa_{n}')):
        e = bpy.data.objects.new(nome, None); e.instance_type = 'COLLECTION'; e.instance_collection = alvo
        e.location = (x, 0, 0); vit.objects.link(e)
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Vitrine_Jotaz', 'Foto')
for o in bpy.data.objects: o.select_set(False)
for o in vit.objects: o.select_set(True)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.region_3d.view_perspective = 'PERSP'; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
            reg = [r for r in a.regions if r.type == 'WINDOW'][0]
            with bpy.context.temp_override(window=w, area=a, region=reg):
                bpy.ops.view3d.view_axis(type='FRONT'); bpy.ops.view3d.view_selected()
for o in vit.objects: o.select_set(False)
bpy.ops.wm.save_mainfile(); print('vitrine pronta', bpy.data.filepath)
