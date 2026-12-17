# planta de cima (1 px = 0,5 m): calçada por submalha (cor), Preenchimento_frestas (vermelho), amarelo das faixas
import pickle, numpy as np
from PIL import Image
H=pickle.load(open("raster_calcada.pkl","rb"))
X0,X1,Z0,Z1=-260,1060,-180,620; S=0.5
W=int((X1-X0)/S); Hh=int((Z1-Z0)/S)
img=np.zeros((Hh,W,3),np.uint8)+30
cor={0:(200,180,140),1:(160,160,200),2:(220,220,220),3:(150,200,150)}
for (gx,gz),(y,k) in H.items():
    x=(gx+.5)*0.25; z=(gz+.5)*0.25; i=int((Z1-z)/S); j=int((x-X0)/S)
    if 0<=i<Hh and 0<=j<W: img[i,j]=cor[k]
Image.fromarray(img).save("mapa_calcadas.png"); print(W,Hh)
