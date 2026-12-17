import bpy, re
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    nomes = list(src.objects)
for rx in (r"AbGLB", r"CaixaGLB", r"PosteGLB", r"^Poste_0", r"Vaso_00", r"Toldo", r"Tree_0\d_._LOD\d$", r"Bush_01_LOD\d$", r"SM_FoliageBush$", r"Corrimao", r"^Escada", r"EscadaLaje_\d+$", r"Degrau_C\d+$", r"Banco|banco", r"Lixeira|lixeira", r"ArCond|arcond|Ar_cond|AC_"):
    l = [x for x in nomes if re.search(rx, x)]
    print(rx, len(l), l[:12])
