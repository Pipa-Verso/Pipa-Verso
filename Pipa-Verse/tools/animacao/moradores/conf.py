import bpy
p="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/conferir_acao.py"
A=globals().get("ACAO_","encolher_medo")
g2={"__name__":"__fila__","bpy":bpy,"ACAO":A,"PASTA_FOTOS":"D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/fotos/",
    "FOTOS":globals().get("FOTOS_",()),
    "CONTATOS":globals().get("CONT_",{"LeftPe":[(0,3),(8,66),(72,99)],"RightPe":[(0,99)]})}
exec(compile(open(p,encoding="utf-8").read(),p,"exec"),g2)
