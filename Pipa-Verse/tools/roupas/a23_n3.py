import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib, time; sys.path.insert(0, os.getcwd())
import camisa, calca, jeans, bermuda, shorts, ali_23 as A; [importlib.reload(m) for m in (camisa, calca, jeans, bermuda, shorts, A)]
def troca(nome, bm, col, cor):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    o = camisa.objeto(nome, bm, col, cor); bm.free(); return o
troca('A12_Ciclista_preto', A.montar_legging(A.CICLISTA, cortar=A.CICLISTA['z_barra']), 'A12_Ciclista', (0.05, 0.05, 0.06, 1))
troca('A8_Legging_flare_rosa', A.montar_legging(A.FLARE, flare=True), 'A8_Legging_flare', (0.9, 0.55, 0.65, 1))
troca('A13_Legging_preto', A.montar_legging(A.LEGGING), 'A13_Legging_saia', (0.05, 0.05, 0.06, 1))
bm, campo, raios = A.montar_saia(A.SAIA_LEG); troca('A13_Saia_preto', bm, 'A13_Legging_saia', (0.1, 0.1, 0.12, 1))
print('folga camadas 13 mm', round(A.conferir_camadas(raios, A.SAIA_LEG) * 1000, 2))
bm, campo = A.montar_saia_pregas(); troca('A10_Saia_plissada_preto', bm, 'A10_Saia_plissada', (0.08, 0.08, 0.09, 1))
bpy.ops.wm.save_mainfile()
