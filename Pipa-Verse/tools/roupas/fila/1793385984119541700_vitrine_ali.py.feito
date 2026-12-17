# 30/10/2026 — vitrine para o Eduardo ver no Blender todos os conjuntos AliExpress prontos, lado a lado.
# Não move nem altera nenhuma peça: cada roupa vira uma "instância de coleção" (empty) posta em fila.
# Colunas = conjuntos (1..15); fileiras para trás = outras cores.
import bpy
from mathutils import Vector
CORES = {
 1: [['A1_Jaqueta','A1_Calca'],['A1_Jaqueta_Roxo','A1_Calca_Roxo'],['A1_Jaqueta_Azul','A1_Calca_Azul']],
 2: [[f'A2_Vestido_{c}',f'A2_Short_{c}',f'A2_Munhequeira_{c}','A2_Meiao'] for c in ('roxo','azul','dourado','rosa','verde','prata')],
 3: [['A3_Top_rosa','A3_Saia_prata','A3_Short_forro_prata','A3_Luva_rosa','A3_Polaina_rosa'],
     ['A3_Top_prata','A3_Saia_rosa','A3_Short_forro_rosa','A3_Luva_prata','A3_Polaina_branca']],
 4: [['A4_Regata_Preta','A4_Calca_Pink','A4_Luvas_Pretas'],['A4_Regata_Branca','A4_Calca_Azul','A4_Luvas_Brancas']],
 5: [['A5_Top_Xadrez','A5_Saia_Jeans','A5_Cinto','A5_Polainas','A5_Lenco']],
 6: [['A6_Jaqueta','A6_Calca','A6_Top']]+[[f'A6_Jaqueta_{c}',f'A6_Calca_{c}','A6_Top'] for c in ('Lilas','Verde','Azul')],
 7: [[f'A7_Calca_{c}'] for c in ('Vermelha','Preta','Cinza')],
 8: [[f'A8_Legging_flare_{c}'] for c in ('rosa','preto','lilas')],
 9: [['A9_Calca_azul'],['A9_Calca_cinza']],
 10:[[f'A10_Saia_plissada_{c}'] for c in ('preto','vermelho','branco','rosa','marinho','cinza','vinho','caramelo')],
 11:[['A11_Moletom','A11_Calca'],['A11_Moletom_Verde','A11_Calca_Verde'],['A11_Moletom_Amarelo','A11_Calca_Amarelo']],
 12:[[f'A12_Ciclista_{c}'] for c in ('preto','branco','rosa','cinza','rosaclaro')],
 13:[[f'A13_Legging_{c}',f'A13_Saia_{c}'] for c in ('preto','cinza','rosa','marinho','marrom')],
 14:[['A14_Short_azul'],['A14_Short_preto']],
 15:[['A15_Short_lacos'],['A15_Short_flores']],
}
APROV = {1,4,5,6,7,9,11,14,15}
corpo = [o for o in bpy.data.collections['Corpo_F'].objects if 'roupa' not in o.name]
# limpa vitrine anterior
v = bpy.data.collections.get('VITRINE')
if v:
    for o in list(v.objects): bpy.data.objects.remove(o)
for c in [c for c in bpy.data.collections if c.name.startswith('VIT_')]: bpy.data.collections.remove(c)
if not v:
    v = bpy.data.collections.new('VITRINE'); bpy.context.scene.collection.children.link(v)
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.name == 'VITRINE': lc.exclude = False; lc.hide_viewport = False
v.hide_viewport = False; v.hide_render = False
DX, DY = 1.7, 1.6
for i, n in enumerate(sorted(CORES)):
    for j, pecas in enumerate(CORES[n]):
        c = bpy.data.collections.new(f'VIT_{n}_{j}')
        for nm in pecas:
            o = bpy.data.objects.get(nm)
            if o: c.objects.link(o)
            else: print('FALTA', nm)
        for o in corpo: c.objects.link(o)
        e = bpy.data.objects.new(f'Vitrine_{n:02d}_{j}', None); e.instance_type = 'COLLECTION'; e.instance_collection = c
        e.location = (i * DX, j * DY, 0); v.objects.link(e)
    cu = bpy.data.curves.new(f'Rot_{n}', 'FONT'); cu.body = f'{n}' + (' OK' if n in APROV else ' NOVO'); cu.size = 0.18; cu.align_x = 'CENTER'
    t = bpy.data.objects.new(f'Vitrine_rotulo_{n:02d}', cu); t.location = (i * DX, -0.3, 1.95); t.rotation_euler = (1.5708, 0, 0); v.objects.link(t)
# viewport: material, enquadrar a vitrine
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != 'VIEW_3D': continue
        s = a.spaces[0]; s.shading.type = 'MATERIAL'; r = s.region_3d
        r.view_location = Vector(((len(CORES) - 1) * DX / 2, 2.5, 1.0)); r.view_distance = 22
        from mathutils import Euler
        r.view_rotation = Euler((1.30, 0, 0)).to_quaternion(); r.view_perspective = 'PERSP'
bpy.ops.wm.save_mainfile()
print('VITRINE OK', len(v.objects))
