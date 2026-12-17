import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "tremor_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__"})
exec(open(B + "conferir_malha_pernas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_M": sorted(a.name for a in bpy.data.actions if a.name.startswith('vm_') and not a.name.endswith('_skate'))})
