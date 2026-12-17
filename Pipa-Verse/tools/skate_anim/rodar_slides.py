import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "encostar_pes_clipe.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_E": ["mn_tailslide", "mn_lipslide"]})
exec(open(B + "destorcer_pernas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_D": ["mn_tailslide", "mn_lipslide"], "GRAVAR": True})
exec(open(B + "assar_grinds.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "GRINDS_ASSAR": [("lipslide", "mn_lipslide", 'L', 'meio'), ("tailslide", "mn_tailslide", 'L', 'tail')]})
exec(open(B + "assar_manuais.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__"})
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_lipslide", "vm_tailslide", "vm_manual", "vm_nose_manual", "vm_casper", "vm_boardslide", "vm_darkslide"]})
