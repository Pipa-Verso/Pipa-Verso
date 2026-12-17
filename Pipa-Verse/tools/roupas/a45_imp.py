import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
CAND = [("WardrobeGear/recqmEyKPwQ58KLNF", "A4_Ref_cargo_chill"), ("WardrobeGear/recTBNc1f5GCqzswv", "A4_Ref_cargo_urban"),
        ("WardrobeGear/9e51286dac9dedaf", "A5_Ref_tie_top"), ("WardrobeGear/recoB36MiLVqIG2v4", "A5_Ref_saia_jeans"),
        ("WardrobeGear/reciS6ILMbmoZGoyi", "A5_Ref_chill_crop")]
for pid, nome in CAND:
    objs = ip.importar(pid, nome, False)
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for pid, nome in CAND:
    for v in ('frente', 'lado'):
        foto.ver('a45_ref_' + nome[3:] + '_' + v, ['Corpo_F', nome], v, perto=((0, 0, 0.75 if 'cargo' in nome else 0.95), 1.6 if 'cargo' in nome else 0.9))
