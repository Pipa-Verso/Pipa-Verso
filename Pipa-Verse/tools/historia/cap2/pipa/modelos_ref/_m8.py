import bpy
bpy.ops.wm.open_mainfile(filepath="D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/Pipas_Modelos_Referencia.blend")
S8 = ['Andorinha','Andorinha_arco_iris','Cobra','Libelula','Passaro','Patang','Peixe_delta','Sereia']
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/montar.py", encoding="utf-8").read(), "montar.py", "exec"), {"__name__": "__fila__", "bpy": bpy, "SO": S8})
exec(compile(open('D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/conferir.py', encoding='utf-8').read(),'conferir.py','exec'), {"__name__":"__fila__","bpy":bpy,"SO_C":S8})
