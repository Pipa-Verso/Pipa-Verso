import bpy, sys, importlib, os, time, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, bone, detalhes as dt, texturas as tx, foto
for m in (camisa, bone, dt, tx, foto): importlib.reload(m)
from mathutils import Vector
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Bones_QuebradaStore.blend"
if os.path.basename(bpy.data.filepath) != 'Bones_QuebradaStore.blend':
    bpy.ops.wm.save_mainfile()
    for c in [c for c in bpy.data.collections if c.name in ('Vitrine_Bermudas', 'Bermudas') or c.name.startswith('BMC_')]:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
col = bpy.data.collections.get('Bones') or bpy.data.collections.new('Bones')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
def montar(patch=False):
    P = bone.GARI; cr = bone.cranio_bvh()
    bm = bmesh.new(); bm.faces.layers.int.new('peca')
    vs, topo = bone.copa(bm, P, cr); bone.dobra_copa(bm, vs); bone.aba(bm, P, vs); bone.botao_topo(bm, topo)
    if patch:    # patch bordado em relevo (7 x 5 cm) na frente da copa
        alvo_ = dt.bvh(bm); O, D = dt.frente(-0.034, 0.034, 1.432, 1.480, 16, 12); dt.grade(bm, alvo_, O, D, eleva=0.0018, tag=6)
    return bm
for nome, pt in (('Bone_qs_base', False), ('Bone_qs_patch_base', True)):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = camisa.objeto(nome, montar(pt), 'Bones', (0.2, 0.2, 0.2, 1)); b.hide_viewport = b.hide_render = True
    print('BN', nome, len(b.data.vertices), 'vert')
for n in range(1, 7):
    nome = f'Bone_N{n}'; o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = bpy.data.objects['Bone_qs_patch_base' if n == 4 else 'Bone_qs_base']
    o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o); o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.BN[n]); print('BNX', nome, round(time.time() - t0, 1))
foto.hdri()
for n in range(1, 7):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Bone_N{n}')
    G = ['Corpo_F', 'Bones']
    foto.ver(f'q33_N{n}_frente', G, 'frente', perto=((0, -0.02, 1.42), 0.42))
    foto.ver(f'q33_N{n}_34', G, '34', perto=((0, -0.02, 1.42), 0.42))
    foto.ver(f'q33_N{n}_lado', G, 'lado', perto=((0, -0.01, 1.42), 0.42))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
