import bpy
src = open('D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/ver.py', encoding='utf-8').read()
src = src.replace('FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/fotos"', 'FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/fotos/quadradas"')
nomes = [c.name for c in bpy.data.collections]
print([n for n in nomes if 'Ref' in n][:10])
g = {"__name__": "__fila__", "bpy": bpy, "FOTOS_PEDIDAS": [n for n in nomes if n.startswith(('Ref2', 'Ref3', 'Ref6'))] + ['Pipa_Plastico_azul', 'Pipa_Raia_cruz_azul', 'Pipa_Plastico_amarelo_preto', 'Pipa_Raia_chevron'], "FOTOS_PERTO": []}
exec(compile(src, 'ver.py', 'exec'), g)
