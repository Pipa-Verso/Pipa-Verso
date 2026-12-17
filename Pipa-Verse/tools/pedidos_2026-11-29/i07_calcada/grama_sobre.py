# Onde o gramado da cidade (Chao_grama_cidade_subestacao) fica ACIMA da face de cima da calçada = grama furando a calçada
import pickle, numpy as np
from sobreposicao import raster
G=pickle.load(open("grama.pkl","rb")); H=pickle.load(open("raster_calcada.pkl","rb"))
# só triângulos do gramado que tocam a área das calçadas (limita a conta)
pos=G["pos"]; T=G["subs"][0]
c=pos[T].mean(1); keep=(c[:,1]>-0.5)&(c[:,1]<2)
# pré-filtro: bbox do triângulo cobre alguma célula de calçada? (usa conjunto de células de 4 m)
cel4=set((gx//16,gz//16) for gx,gz in H)
sel=[i for i in np.where(keep)[0] if (int(np.floor(c[i,0]/4)),int(np.floor(c[i,2]/4))) in cel4]
print("triângulos do gramado perto de calçada:",len(sel))
F=raster(pos,[T[sel]],[0])
fura=[(k,F[k][0]-H[k][0]) for k in F if k in H and F[k][0]>H[k][0]-0.002]
print("células 0,25 m onde a grama aparece na calçada:",len(fura),"=%.1f m²"%(len(fura)*0.0625))
pickle.dump(fura,open("grama_fura.pkl","wb"))
xs=np.array([((k[0]+.5)*.25,(k[1]+.5)*.25,d) for k,d in fura])
if len(xs):
    print("dy máx %.3f  méd %.3f"%(xs[:,2].max(),xs[:,2].mean()))
