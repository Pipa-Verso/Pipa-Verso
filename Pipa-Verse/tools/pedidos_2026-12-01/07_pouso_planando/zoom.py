import sys,os
from PIL import Image
d=r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\07_pouso_planando\quadros"
ims=[]
for i in range(int(sys.argv[1]),int(sys.argv[2])+1):
    im=Image.open(os.path.join(d,f"p_{i:04d}.jpg"));w,h=im.size
    ims.append(im.crop((int(w*0.3),int(h*0.15),int(w*0.75),int(h*0.85))).resize((int(w*0.45*1.6),int(h*0.7*1.6))))
W=sum(i.size[0] for i in ims[:4]);H=ims[0].size[1]*((len(ims)+3)//4)
s=Image.new("RGB",(W,H))
for k,i in enumerate(ims): s.paste(i,((k%4)*i.size[0],(k//4)*i.size[1]))
s.save(os.path.join(os.path.dirname(d),sys.argv[3]),quality=90)
