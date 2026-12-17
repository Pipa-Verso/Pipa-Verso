import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import importar_pecas as ip; importlib.reload(ip)
import unity_mesh as um, corpo_jogo as CJ; importlib.reload(CJ)
ID = "AvatarBase/recmdZ4c4ENEO817"
ip.MUNDO.clear()
objs = ip.importar(ID, "Digo_genies", True)
ao = ip.esqueleto(objs, "Esq_Digo_genies", (0, 0, 0))
P = ip.ler_peca(ip.PECAS_DIR + "/AvatarBase_recmdZ4c4ENEO817.asset", True)
partes = [(um.ler_malha(p['malha']), p['ossos']) for p in P if p['malha']]
H = CJ.montar(partes, 'Male', 'Heavy', 'menino')
for o, v in zip(objs, H):
    o.shape_key_add(name='Base', from_mix=False); k = o.shape_key_add(name='Forte', from_mix=False)
    k.data.foreach_set('co', np.asarray(v, dtype=np.float64).ravel()); k.value = 1.0
    o.data.shade_smooth()
    if o.get('papel') == 'pele':
        b = o.data.materials[0].node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (0.55, 0.36, 0.26, 1); b.inputs['Roughness'].default_value = 0.6
# referência: o Digo de hoje no jogo
col = bpy.data.collections.new('Referencia_Digo_atual'); bpy.context.scene.collection.children.link(col)
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Personagens/digo_novo/digo_novo.glb")
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
raiz = [o for o in novos if o.parent is None]
for r in raiz: r.location.x += 0.8
bpy.context.view_layer.update()
import mathutils
zs = [ (o.matrix_world @ mathutils.Vector(c)).z for o in novos if o.type == 'MESH' for c in o.bound_box]
print('digo ref altura', round(max(zs) - min(zs), 3), 'objs', len(novos), [o.name for o in novos if o.type == 'MESH'])
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies.blend")
