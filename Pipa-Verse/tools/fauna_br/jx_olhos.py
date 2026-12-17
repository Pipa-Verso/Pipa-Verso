import bpy, os
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animais\Onca\Texturas"
o = bpy.data.objects["Object_312"]; me = o.data
print("uv:", [u.name for u in me.uv_layers])
sc = bpy.context.scene; eng = sc.render.engine; sc.render.engine = 'CYCLES'; amostras = sc.cycles.samples; sc.cycles.samples = 4
m = bpy.data.materials["Ojos.007"]; nt = m.node_tree
img = bpy.data.images.new("Onca_Ojos_Cor", 1024, 1024); tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img; nt.nodes.active = tn
oculto = o.hide_get(); o.hide_set(False)
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
sc.render.bake.use_pass_direct = False; sc.render.bake.use_pass_indirect = False; sc.render.bake.use_pass_color = True; sc.render.bake.margin = 8
bpy.ops.object.bake(type='DIFFUSE')
img.filepath_raw = os.path.join(DEST, "Onca_Ojos_Cor.png"); img.file_format = 'PNG'; img.save()
px = list(img.pixels); n = len(px) // 4; cheios = sum(1 for i in range(n) if px[i*4+3] > 0.5)
print("assado", img.size[:], "pixels com cor", cheios)
nt.nodes.remove(tn); bpy.data.images.remove(img); o.hide_set(oculto)
sc.render.engine = eng; sc.cycles.samples = amostras
