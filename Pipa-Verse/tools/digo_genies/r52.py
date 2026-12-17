import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import uv_fora, foto; importlib.reload(uv_fora); importlib.reload(foto)
for o, p in (('Camiseta_Digo_M', 'Camiseta_Digo'), ('Bermuda_Digo_M', 'Bermuda_Digo'), ('Meia_Digo_M', 'Meia_Digo'), ('Tenis_Digo_M', 'Tenis_Digo')):
    print(o, uv_fora.corrigir(bpy.data.objects[o], p))
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v37_frente', G, 'frente', perto=((0.0, 0.0, 0.80), 0.9)); foto.ver('v37_34c', G, '34c', perto=((0.0, 0.0, 0.80), 0.9))
