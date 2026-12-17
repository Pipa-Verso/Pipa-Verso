import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "gerar_darkslide.py", encoding="utf-8").read())
g = {"bpy": bpy, "__name__": "__fila__", "ACOES_D": ["mn_darkslide"], "GRAVAR": True}
exec(open(B + "destorcer_pernas.py", encoding="utf-8").read(), g)
g = {"bpy": bpy, "__name__": "__fila__", "GRINDS_ASSAR": [("darkslide", "mn_darkslide", 'L', 'meio')]}
exec(open(B + "assar_grinds.py", encoding="utf-8").read(), g)
g = {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_darkslide"]}
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), g)
