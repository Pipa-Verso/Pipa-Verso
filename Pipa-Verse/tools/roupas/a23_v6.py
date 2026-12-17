import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import camisa, texturas, ali_23 as A; [importlib.reload(m) for m in (camisa, texturas, A)]
L = A.cor_hex
def nova_malha(nome, bm):
    o = bpy.data.objects[nome]; me = bpy.data.meshes.new(nome); bm.to_mesh(me)
    for p in me.polygons: p.use_smooth = True
    old = o.data; o.data = me; bpy.data.meshes.remove(old); me.name = nome; return me
bm, campo = A.montar_vestido(); me0 = nova_malha('A2_Vestido_roxo', bm); bm.free()
for c in ('roxo', 'azul', 'dourado', 'rosa', 'verde', 'prata'):
    n = 'A2_Vestido_' + c
    if c != 'roxo':
        o = bpy.data.objects[n]; old = o.data; o.data = me0.copy(); o.data.name = n; bpy.data.meshes.remove(old)
    A.fazer_paete(n, A.cfg_cor(c, z_ziper=0.98))
bpy.ops.wm.save_mainfile()
bm, campo = A.montar_cropped(); me1 = nova_malha('A3_Top_rosa', bm); bm.free()
o = bpy.data.objects['A3_Top_prata']; old = o.data; o.data = me1.copy(); o.data.name = 'A3_Top_prata'; bpy.data.meshes.remove(old)
A.fazer_paete('A3_Top_rosa', A.cfg_cor('top_rosa', z_ziper=1.10, var=0.12, iris=L('#E8D4FF')))
A.fazer_paete('A3_Top_prata', A.cfg_cor('top_prata', z_ziper=1.10, var=0.18, iris=L('#E6DDF4')))
bpy.ops.wm.save_mainfile()
