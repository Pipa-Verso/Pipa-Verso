import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, bmesh, sys, importlib; sys.path.insert(0, os.getcwd())
import camisa, texturas as tx, ali_23 as A; [importlib.reload(m) for m in (camisa, tx, A)]
from mathutils.bvhtree import BVHTree
L = A.cor_hex
def juntar(fns, nome, col):
    bm = bmesh.new()
    for f in fns:
        b = f(); me = bpy.data.meshes.new('tmp'); b.to_mesh(me); b.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    o = bpy.data.objects.get(nome)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); old = o.data; o.data = me; bpy.data.meshes.remove(old); me.name = nome
    for p in me.polygons: p.use_smooth = True
    bm.free(); return o
for n, c in (('A3_Polaina_rosa', dict(cor=L('#F4A8CC'), claro=L('#FFE0F0'), cetim=L('#F7B6D4'))), ('A3_Polaina_branca', dict(cor=L('#F4F2F4'), claro=L('#FFFFFF'), cetim=L('#EEEAF0')))):
    o = juntar([lambda: A.polaina(1), lambda: A.polaina(-1)], n, 'A3_Acessorios')
    A.fazer_paete(n, dict(c, larg=5.0, tags_cetim=(0, 3, 9, 10)))
# conferência: polaina esquerda x direita e polaina x meião (BVH overlap)
def bvh_lado(o, sinal):
    V = [v.co.copy() for v in o.data.vertices]; F = [tuple(p.vertices) for p in o.data.polygons if (o.data.vertices[p.vertices[0]].co.x > 0) == (sinal > 0)]
    return BVHTree.FromPolygons(V, F)
o = bpy.data.objects['A3_Polaina_rosa']; m = bpy.data.objects['A2_Meiao']
print('polaina E x D: cruzamentos', len(bvh_lado(o, 1).overlap(bvh_lado(o, -1))))
bo = BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
bmn = BVHTree.FromPolygons([v.co for v in m.data.vertices], [tuple(p.vertices) for p in m.data.polygons])
print('polaina x meião: cruzamentos', len(bo.overlap(bmn)))
bpy.ops.wm.save_mainfile()
