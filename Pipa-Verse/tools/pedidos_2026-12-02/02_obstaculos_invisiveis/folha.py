# Monta folha 4x4 de quadros do vídeo (tempo=(N-1)/4 s). Uso: python folha.py ini passo saida
import sys
from PIL import Image, ImageDraw
d="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/videos/obstaculos_invisiveis/quadros/"
ini,passo,out=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]
F=Image.new("RGB",(4*480,4*270))
for i in range(16):
    n=ini+i*passo
    try: im=Image.open(d+"q_%04d.jpg"%n).resize((480,270))
    except: continue
    ImageDraw.Draw(im).text((200,250),"%.2fs"%((n-1)/4),fill=(255,0,0))
    F.paste(im,((i%4)*480,(i//4)*270))
F.save(out)
