import sys
from PIL import Image
src,nome=sys.argv[1],sys.argv[2]
s=Image.open(src).convert('RGB'); W=s.size[0]/1920
z='D:/Pipa Verse/Pipa-Verse/Avatar/Otavio_fotos/zoom/'
s.crop((0,int(57*W),int(1900*W),int(1027*W))).save(z+nome+'.png')
for i in range(3,len(sys.argv),5):
    n,x0,y0,x1,y1=sys.argv[i:i+5]; x0,y0,x1,y1=map(float,(x0,y0,x1,y1))
    c=s.crop((int(x0*W),int(y0*W),int(x1*W),int(y1*W)))
    f=max(1,1000/max(c.size)); c.resize((int(c.size[0]*f),int(c.size[1]*f)),Image.LANCZOS).save(z+n+'.png')
print('ok')
