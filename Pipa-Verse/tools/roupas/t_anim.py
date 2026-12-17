import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto; importlib.reload(P); importlib.reload(foto)
gen = bpy.data.objects['Genies_teste']; esq = bpy.data.objects['Esq_F']; P.zerar(esq)
print('ANIM encaixe', P.preparar_genies(esq, gen))
P.seguir(esq, gen, 'andar_jeito_1_APROVADA', 0, sem_raiz=True)
# repouso do nosso corpo no quadro 0 deve ficar perto do repouso (sem esticar osso): mede comprimento dos membros
def comp(a, b): return (esq.pose.bones[a].head - esq.pose.bones[b].head).length
def compr(a, b): return (esq.data.bones[a].head_local - esq.data.bones[b].head_local).length
for a, b in (('LeftArmTwist1Bind', 'LeftForeArmTwist1Bind'), ('LeftForeArmTwist1Bind', 'LeftHandBind'), ('LeftUpLegTwist1Bind', 'LeftLegTwist1Bind'), ('LeftLegTwist1Bind', 'LeftFootBind'), ('SpineBind', 'HeadBind')):
    print('ANIM osso', a, b, round(comp(a, b) * 1000, 1), round(compr(a, b) * 1000, 1))
foto.hdri()
for q in (0, 19, 38, 57):
    P.seguir(esq, gen, 'andar_jeito_1_APROVADA', q)
    foto.ver(f'an_andar_{q}', ['Corpo_F', 'Gari'], 'lado', perto=((0, 0, 0.9), 2.0))
P.zerar(esq)
