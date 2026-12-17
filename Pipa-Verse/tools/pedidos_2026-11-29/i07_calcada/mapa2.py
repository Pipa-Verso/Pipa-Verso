import pickle, numpy as np
from PIL import Image, ImageDraw
from malha_unity import ler
from analisar import tris_sub
B=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/"
X0,X1,Z0,Z1=-260,1060,-180,620; S=0.5
img=Image.open("mapa_calcadas.png").convert("RGB"); d=ImageDraw.Draw(img)
def px(x,z): return ((x-X0)/S,(Z1-z)/S)
for nome,cor in (("R1_MalhaViaria_Asfalto",(90,90,90)),("R1_MalhaViaria_Sinalizacao_amarela",(255,220,0))):
    m=ler(B+nome+".asset")
    for k in range(len(m["subs"])):
        T=tris_sub(m,k); P=m["pos"]
        for t in T: d.polygon([px(P[i][0],P[i][2]) for i in t],fill=cor)
img.save("mapa2.png")
