import bpy
p="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/prova.py"
V=[{"P_PF":0.02},{"P_PF":0.03,"P_PU":-0.10},{"P_PU":-0.11},{"P_PF":0.02,"P_PL":0.17},{"P_CL":0.15,"P_CU":-0.40}]
exec(compile(open(p,encoding="utf-8").read(),p,"exec"),{"__name__":"__fila__","bpy":bpy,"VAR_":V,"FRS_":[34,55,61]})
