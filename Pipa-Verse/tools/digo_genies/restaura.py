import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip; importlib.reload(ip)
ip.MUNDO.clear()
objs = ip.importar("AvatarBase/recmdZ4c4ENEO817", "tmp_base", True)
novo = [o for o in objs if o.name.endswith('_3_pele')][0]
nomes = [g.name for g in novo.vertex_groups]
pesos = [[(novo.vertex_groups[e.group].name, e.weight) for e in v.groups] for v in novo.data.vertices]
alvo = bpy.data.objects['Digo_genies_3_pele']
mats = list(alvo.data.materials)
alvo.data = novo.data; alvo.data.name = 'Digo_genies_3_pele'
alvo.data.materials.clear()
for m in mats: alvo.data.materials.append(m)
for g in list(alvo.vertex_groups): alvo.vertex_groups.remove(g)
for n in nomes: alvo.vertex_groups.new(name=n)
for i, ws in enumerate(pesos):
    for n, w in ws: alvo.vertex_groups[n].add([i], w, 'REPLACE')
for m in list(alvo.modifiers):
    if m.type == 'MASK': alvo.modifiers.remove(m)
if not alvo.data.shape_keys:
    alvo.shape_key_add(name='Base', from_mix=False); k = alvo.shape_key_add(name='Digo', from_mix=False); k.value = 1.0
alvo.data.shade_smooth()
for o in objs: bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(bpy.data.collections['tmp_base'])
print('restaurado', len(alvo.data.vertices), 'grupos', [g.name for g in alvo.vertex_groups])
