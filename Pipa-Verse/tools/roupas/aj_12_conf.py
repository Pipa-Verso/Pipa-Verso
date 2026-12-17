import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, foto
corpo = camisa.corpo_bvh(); o = bpy.data.objects['A9_Calca_azul']
for v in o.data.vertices:
    h = corpo.find_nearest(v.co)
    if h[0] is not None and (v.co - h[0]).dot(h[1]) < 0.002: print('perto', tuple(round(c,3) for c in v.co), round((v.co - h[0]).dot(h[1])*1000,1))
foto.ver('aj_9_virilha', ['Corpo_F', 'A9_Calca'], 'frente', perto=((0.0, 0.0, 0.70), 0.35))
foto.ver('aj_9_lado', ['Corpo_F', 'A9_Calca'], 'lado')
foto.ver('aj_9_costas', ['Corpo_F', 'A9_Calca'], 'costas')
