import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
G = bpy.data.collections['Genies_guias']
for o in G.objects: o.hide_viewport = o.name not in ('LT2_guide', 'LB1_guide', 'HAT_guide', 'mannequin')
for o in G.objects:
    if o.type == 'MESH' and o.name != 'mannequin':
        o.modifiers.clear(); w = o.modifiers.new('fio', 'WIREFRAME'); w.thickness = 0.0015; w.use_replace = False
foto.ver('r3_lt2_frente', ['Genies_guias'], 'frente')
foto.ver('r3_lt2_lado', ['Genies_guias'], 'lado')
for o in G.objects: o.hide_viewport = o.name not in ('LT1_guide', 'mannequin')
foto.ver('r3_lt1_frente', ['Genies_guias'], 'frente')
for o in G.objects: o.hide_viewport = False
