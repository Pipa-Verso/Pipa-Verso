import bpy
ACAO = "segurar_bau_esc55"; SAIDA_NOME = "segurar_bau"; PAI = "bau_ref_pai"; GLB = False; ESCALA = 0.55
OBJ = [o.name for o in bpy.data.collections["bau_ref"].all_objects if o.type == 'MESH']
print("pai escala", [round(s, 4) for s in bpy.data.objects[PAI].matrix_world.to_scale()])
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\unity\exportar_loja_unity.py", encoding="utf-8").read())
