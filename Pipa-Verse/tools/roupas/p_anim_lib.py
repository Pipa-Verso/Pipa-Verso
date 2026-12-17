import bpy
p = r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/gari_varrer_2026-10-29.blend"
ACOES = ['gari_varrer_APROVADA', 'gari_andar_vassoura_APROVADA', 'andar_jeito_1_APROVADA', 'andar_apressado_APROVADA',
         'pular_correndo_APROVADA', 'soco_direto_APROVADA', 'cadeira_sentado', 'cadeira_sentar', 'subir_escada_andar_APROVADA', 'escalar_laje_APROVADA',
         'subir_escada_correr_v3_APROVADA']
with bpy.data.libraries.load(p, link=False) as (src, dst):
    dst.objects = ['Genies']; dst.actions = [a for a in ACOES if a in src.actions]
col = bpy.data.collections.get('Teste_Anim') or bpy.data.collections.new('Teste_Anim')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in dst.objects:
    if o: col.objects.link(o); o.name = 'Genies_teste'
g = bpy.data.objects['Genies_teste']
print('GEN', g.type, tuple(g.location), tuple(g.scale), g.parent, len(g.data.bones) if g.type == 'ARMATURE' else None)
print('GEN ossos', [b.name for b in g.data.bones][:90])
print('GEN acoes', [(a.name, tuple(a.frame_range)) for a in dst.actions if a])
lc = bpy.context.view_layer.layer_collection.children.get('Teste_Anim'); lc.hide_viewport = True
