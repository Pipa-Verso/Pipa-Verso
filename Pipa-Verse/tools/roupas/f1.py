import sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
F = ['Corpo_F', 'Ref_camisa_social_F', 'Ref_calca_social_F', 'Ref_bone_F', 'Esqueleto_Esq_F']
M = ['Corpo_M', 'Ref_camisa_social_M', 'Ref_calca_social_M', 'Ref_bone_M', 'Esqueleto_Esq_M']
foto.ver('r1_ambos', F + M, 'frente')
foto.ver('r1_F_lado', F, 'lado')
foto.ver('r1_corpo_F', ['Corpo_F', 'Esqueleto_Esq_F'], 'frente')
