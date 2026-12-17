import sys
from PIL import Image
n=sys.argv[1]; lados=['deMenosX','deMaisZ','deMaisX','deMenosZ']
ims=[Image.open(n+'_'+s+'.png') for s in lados]
W=sum(i.width for i in ims)+30; H=max(i.height for i in ims)
o=Image.new('RGB',(W,H),(255,255,255)); x=0
for i in ims: o.paste(i,(x,H-i.height)); x+=i.width+10
k=max(1,min(4,1600//W)); o=o.resize((o.width*k,o.height*k),Image.NEAREST); o.save(n+'_todas.png'); print(o.size)
