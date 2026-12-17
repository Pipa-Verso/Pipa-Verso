import os, sys
from PIL import Image
q=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','quadros')
def folha(ini,fim,nome,col=5):
    fs=[os.path.join(q,'q_%04d.jpg'%i) for i in range(ini,fim+1) if os.path.exists(os.path.join(q,'q_%04d.jpg'%i))]
    ims=[Image.open(f) for f in fs]; w,h=ims[0].size; s=0.38; w2,h2=int(w*s),int(h*s)
    lin=(len(ims)+col-1)//col; out=Image.new('RGB',(w2*col,h2*lin))
    for i,im in enumerate(ims): out.paste(im.resize((w2,h2)),((i%col)*w2,(i//col)*h2))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)),nome),quality=82)
folha(1,18,'f01_lancamento_0-9s.jpg')
folha(53,67,'f04_pinca_recolher_26-33s.jpg')
folha(67,86,'f05_puxada_carretel_33-43s.jpg')
folha(87,106,'f06_enrosco_chegada_43-53s.jpg')
folha(107,116,'f07_fio_solto_53-58s.jpg')
folha(117,136,'f08_emenda_58-68s.jpg')
print('ok')
