import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "gerar_ollie_v2.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__"})
exec(open(B + "destorcer_pernas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_D": ["xl_ollie_v2", "xl_nollie_v2"], "GRAVAR": True})
exec(open(B + "assar_aereas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__"})
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_" + n for n in ("kickflip","heelflip","pop_shove_it","shove_360","varial_kickflip","varial_heelflip","hardflip","inward_heelflip","tre_flip","laser_flip","double_kickflip","impossible","nollie","fs_180","bs_180","bigspin")]})
