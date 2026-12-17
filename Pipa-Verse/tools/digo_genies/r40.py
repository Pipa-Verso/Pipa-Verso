import bpy, bmesh, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
o = bpy.data.objects['Camiseta_Digo_M']
bm = bmesh.new(); bm.from_mesh(o.data); kb = o.data.shape_keys.key_blocks['Digo']
for v in bm.verts: v.co = kb.data[v.index].co
lay = bm.faces.layers.int.get('peca'); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] == 11], context='FACES')
me = bpy.data.meshes.new('tmp_sem_punho'); bm.to_mesh(me); bm.free()
t = bpy.data.objects.new('tmp_sem_punho', me); t.data.materials.append(o.data.materials[0])
col = bpy.data.collections.new('tmp_ver'); bpy.context.scene.collection.children.link(col); col.objects.link(t)
foto.ver('v19_sem_punho', ['Digo_genies', 'tmp_ver'], 'frente', perto=((0.24, 0.0, 0.98), 0.3))
bpy.data.objects.remove(t); bpy.data.meshes.remove(me); bpy.data.collections.remove(col)
