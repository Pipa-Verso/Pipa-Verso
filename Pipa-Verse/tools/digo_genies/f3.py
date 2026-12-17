import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
for v in ['frente', 'lado2', '34']:
    foto.ver('c_digo_' + v, ['Referencia_Digo_atual'], v, perto=((0.795, -0.03, 1.42), 0.75))
    foto.ver('c_genies_' + v, ['Digo_genies', 'Esqueleto_Esq_Digo_genies'], v, perto=((0, 0, 1.33), 0.62))
