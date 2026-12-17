import re, collections
src=open("plano11b.py",encoding="utf-8").read().split("# 1) Poste_043")[0]
exec(src)
o=P(C030); print("o",o, "guia", ASF_B.distance(Point(o[0],o[1])))
mot=collections.Counter(); ok=[]
for gx in np.arange(o[0]-40,o[0]+40.1,1.5):
  for gz in np.arange(o[1]-40,o[1]+40.1,1.5):
    if math.hypot(gx-o[0],gz-o[1])>40: continue
    g=ASF_B.distance(Point(gx,gz))
    if g<0.6 or g>1.2: continue
    lv=livre(gx,gz,None)
    if lv: mot["livre:"+re.sub(r"[\d.]+","N",lv)]+=1; continue
    p=(gx,gz,o[2]); m=vao(o,p,"ilha")
    if m: mot[re.sub(r"[\d.]+","N",m)[:70]]+=1
    else: ok.append((round(gx,1),round(gz,1)))
print(mot.most_common(12)); print(len(ok), ok[:20])
